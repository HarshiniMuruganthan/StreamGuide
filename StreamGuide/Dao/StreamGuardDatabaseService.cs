
using Microsoft.Data.SqlClient;
using StreamGuide.Entity;
using StreamGuide.Util;
using Stream = StreamGuide.Entity.Stream;
namespace StreamGuide.Dao
{
    public class StreamGuardDatabaseService : IStreamGuardService, IStreamGuardDao
    {
        private readonly string connectionString;


        public StreamGuardDatabaseService()
        {
            connectionString = PropertyUtil.GetConnectionString();
        }

        // Constructor for NUnit testing
        public StreamGuardDatabaseService(string testConnectionString)
        {
            connectionString = testConnectionString;
        }

        //StartStream
        public Stream StartStream(int streamerId, string title)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            string query = @"
                INSERT INTO StreamTable
                (StreamerID, Title, StartedAt, StreamStatus)
                OUTPUT INSERTED.StreamID
                VALUES (@StreamerID, @Title, @StartedAt, @Status)";

            using SqlCommand command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@StreamerID", streamerId);
            command.Parameters.AddWithValue("@Title", title);
            command.Parameters.AddWithValue("@StartedAt", DateTime.Now);
            command.Parameters.AddWithValue("@Status", "Live");

            int streamId = (int)command.ExecuteScalar()!;

            return new Stream(
                streamId,
                streamerId,
                title,
                DateTime.Now,
                null,
                "Live"
            );
        }
        //EndStream
        public void EndStream(int streamId)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            string query = @"
        UPDATE StreamTable
        SET StreamStatus = @Status,
            EndedAt = @EndedAt
        WHERE StreamID = @StreamID
          AND StreamStatus = 'Live'";

            using SqlCommand command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@Status", "Ended");
            command.Parameters.AddWithValue("@EndedAt", DateTime.Now);
            command.Parameters.AddWithValue("@StreamID", streamId);

            int rowsAffected = command.ExecuteNonQuery();

            if (rowsAffected == 0)
            {
                throw new Exception("Stream not found or already ended.");
            }
        }
        public ChatMessage PostMessage(int streamId, int viewerId, string content)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            // Check whether the stream is live
            string checkQuery = @"
        SELECT COUNT(*)
        FROM StreamTable
        WHERE StreamID = @StreamID
        AND StreamStatus = 'Live'";

            using SqlCommand checkCommand =
                new SqlCommand(checkQuery, connection);

            checkCommand.Parameters.AddWithValue("@StreamID", streamId);

            int streamExists = (int)checkCommand.ExecuteScalar()!;

            if (streamExists == 0)
            {
                throw new Exception("Stream is not live or does not exist.");
            }

            // Check whether the viewer is banned
            string banQuery = @"
        SELECT COUNT(*)
        FROM ViewerBan
        WHERE ViewerID = @ViewerID
        AND StreamID = @StreamID
        AND BannedUntil > GETDATE()";

            using SqlCommand banCommand =
                new SqlCommand(banQuery, connection);

            banCommand.Parameters.AddWithValue("@ViewerID", viewerId);
            banCommand.Parameters.AddWithValue("@StreamID", streamId);

            int isBanned = (int)banCommand.ExecuteScalar()!;

            if (isBanned > 0)
            {
                throw new Exception("Viewer is currently banned.");
            }

            DateTime postedAt = DateTime.Now;

            string insertQuery = @"
        INSERT INTO ChatMessage
        (StreamID, ViewerID, Content, PostedAt, ChatStatus)
        OUTPUT INSERTED.MessageId
        VALUES
        (@StreamID, @ViewerID, @Content, @PostedAt, @Status)";

            using SqlCommand insertCommand =
                new SqlCommand(insertQuery, connection);

            insertCommand.Parameters.AddWithValue("@StreamID", streamId);
            insertCommand.Parameters.AddWithValue("@ViewerID", viewerId);
            insertCommand.Parameters.AddWithValue("@Content", content);
            insertCommand.Parameters.AddWithValue("@PostedAt", postedAt);
            insertCommand.Parameters.AddWithValue("@Status", "Visible");

            int messageId = Convert.ToInt32(insertCommand.ExecuteScalar());

            return new ChatMessage(
                messageId,
                streamId,
                viewerId,
                content,
                postedAt,
                "Visible"
            );
        }
        //ScoreMessage
        public int ScoreMessage(int messageId)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            // Get message content
            string messageQuery = @"
        SELECT Content
        FROM ChatMessage
        WHERE MessageId = @MessageID";

            using SqlCommand messageCommand =
                new SqlCommand(messageQuery, connection);

            messageCommand.Parameters.AddWithValue("@MessageID", messageId);

            object? result = messageCommand.ExecuteScalar();

            if (result == null)
            {
                throw new Exception("Message not found.");
            }

            string content = result.ToString()!;

            // Get banned terms
            string termsQuery = "SELECT Term FROM BannedTerm";

            using SqlCommand termsCommand =
                new SqlCommand(termsQuery, connection);

            using SqlDataReader reader = termsCommand.ExecuteReader();

            int score = 0;

            while (reader.Read())
            {
                string term = reader["Term"].ToString()!;

                if (!string.IsNullOrWhiteSpace(term) &&
                    content.Contains(term, StringComparison.OrdinalIgnoreCase))
                {
                    score += 50;
                }
            }

            return score;
        }

        //HideMessage
        public void HideMessage(int messageId, string reason)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                string updateQuery = @"
            UPDATE ChatMessage
            SET ChatStatus = @Status
            WHERE MessageId = @MessageID";

                using SqlCommand updateCommand =
                    new SqlCommand(updateQuery, connection, transaction);

                updateCommand.Parameters.AddWithValue("@Status", "Hidden");
                updateCommand.Parameters.AddWithValue("@MessageID", messageId);

                int rowsAffected = updateCommand.ExecuteNonQuery();

                if (rowsAffected == 0)
                {
                    throw new Exception("Message not found.");
                }

                string actionQuery = @"
            INSERT INTO ModerationAction
            (MessageID, ActionType, Reason, ActedAt)
            VALUES
            (@MessageID, @ActionType, @Reason, @ActedAt)";

                using SqlCommand actionCommand =
                    new SqlCommand(actionQuery, connection, transaction);

                actionCommand.Parameters.AddWithValue("@MessageID", messageId);
                actionCommand.Parameters.AddWithValue("@ActionType", "Hide");
                actionCommand.Parameters.AddWithValue("@Reason", reason);
                actionCommand.Parameters.AddWithValue("@ActedAt", DateTime.Now);

                actionCommand.ExecuteNonQuery();

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        //EscalateToHumanMod
        public void EscalateToHumanMod(int messageId)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                string checkQuery = @"
            SELECT COUNT(*)
            FROM ChatMessage
            WHERE MessageId = @MessageID";

                using SqlCommand checkCommand =
                    new SqlCommand(checkQuery, connection, transaction);

                checkCommand.Parameters.AddWithValue("@MessageID", messageId);

                int messageExists = (int)checkCommand.ExecuteScalar()!;

                if (messageExists == 0)
                {
                    throw new Exception("Message not found.");
                }

                string updateQuery = @"
            UPDATE ChatMessage
            SET ChatStatus = @Status
            WHERE MessageId = @MessageID";

                using SqlCommand updateCommand =
                    new SqlCommand(updateQuery, connection, transaction);

                updateCommand.Parameters.AddWithValue("@Status", "Escalated");
                updateCommand.Parameters.AddWithValue("@MessageID", messageId);

                updateCommand.ExecuteNonQuery();

                string actionQuery = @"
            INSERT INTO ModerationAction
            (MessageID, ActionType, Reason, ActedAt)
            VALUES
            (@MessageID, @ActionType, @Reason, @ActedAt)";

                using SqlCommand actionCommand =
                    new SqlCommand(actionQuery, connection, transaction);

                actionCommand.Parameters.AddWithValue("@MessageID", messageId);
                actionCommand.Parameters.AddWithValue("@ActionType", "Escalate");
                actionCommand.Parameters.AddWithValue(
                    "@Reason", "Requires human moderator review");
                actionCommand.Parameters.AddWithValue("@ActedAt", DateTime.Now);

                actionCommand.ExecuteNonQuery();

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        //BanViewer
        public void BanViewer(int viewerId, int streamId, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentException("Ban duration must be greater than zero.");
            }

            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            DateTime bannedAt = DateTime.Now;
            DateTime bannedUntil = bannedAt.Add(duration);

            string query = @"
        IF EXISTS (
            SELECT 1
            FROM ViewerBan
            WHERE ViewerID = @ViewerID
              AND StreamID = @StreamID
        )
        BEGIN
            UPDATE ViewerBan
            SET BannedAt = @BannedAt,
                BannedUntil = @BannedUntil
            WHERE ViewerID = @ViewerID
              AND StreamID = @StreamID
        END
        ELSE
        BEGIN
            INSERT INTO ViewerBan
            (ViewerID, StreamID, BannedAt, BannedUntil)
            VALUES
            (@ViewerID, @StreamID, @BannedAt, @BannedUntil)
        END";

            using SqlCommand command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@ViewerID", viewerId);
            command.Parameters.AddWithValue("@StreamID", streamId);
            command.Parameters.AddWithValue("@BannedAt", bannedAt);
            command.Parameters.AddWithValue("@BannedUntil", bannedUntil);

            command.ExecuteNonQuery();
        }
        public bool IsViewerBanned(int viewerId, int streamId)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            string query = @"
        SELECT COUNT(*)
        FROM ViewerBan
        WHERE ViewerID = @ViewerID
          AND StreamID = @StreamID
          AND BannedUntil > GETDATE()";

            using SqlCommand command =
                new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@ViewerID", viewerId);
            command.Parameters.AddWithValue("@StreamID", streamId);

            int count = Convert.ToInt32(command.ExecuteScalar());

            return count > 0;
        }
        public void LiftBan(int viewerId, int streamId)
        {
            using SqlConnection connection =
                new SqlConnection(connectionString);

            connection.Open();

            string query = @"
        DELETE FROM ViewerBan
        WHERE ViewerID = @ViewerID
          AND StreamID = @StreamID";

            using SqlCommand command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@ViewerID", viewerId);
            command.Parameters.AddWithValue("@StreamID", streamId);

            int rowsAffected = command.ExecuteNonQuery();

            if (rowsAffected == 0)
            {
                throw new Exception("No active ban record found.");
            }
        }

    }
}
