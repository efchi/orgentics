using System.Collections.Concurrent;

namespace Orgentics.Core
{
    class TicketModel(Guid id, Guid conversationId)
    {
        public Guid Id { get; internal set; } = id;
        public Guid ConversationId { get; internal set; } = conversationId;
        public bool Closed { get; internal set; } = false;

        // In theory, the message list does not need to be thread safe,
        // since only one agent at time will access it.
        public List<TicketMessageModel> Messages { get; private set; } = [];
    }

    class TicketMessageModel
    {
        public DateTime Utc { get; set; }
        public string SourceRoleName { get; set; } = string.Empty;
        public string TargetRoleName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    class Tickets
    {
        // Internal for debugging convenience.
        internal readonly static ConcurrentDictionary<Guid, TicketModel> Entries = new();

        internal static bool Get(Guid ticketId, out TicketModel? ticket) =>
            Entries.TryGetValue(ticketId, out ticket);
        
        /// <summary>
        /// Opens a new ticket, adding an initial message and notifying the target Role.
        /// </summary>
        public static Guid Open(Guid conversationId, string message, string sourceRoleName, string targetRoleName)
        {
            if (sourceRoleName == targetRoleName)
                throw new InvalidOperationException("Source and target role names cannot be the same");

            if (!Conversation.Get(conversationId, out var conversation))
                throw new InvalidOperationException($"Conversation with ID '{conversationId}' not found");

            // Create ticket.
            Guid ticketId;
            do { ticketId = Guid.NewGuid(); }
            while (!Entries.TryAdd(ticketId, new TicketModel(ticketId, conversationId)));

            // Add first message to ticket.
            Entries[ticketId].Messages.Add(new TicketMessageModel
            {
                Utc = DateTime.UtcNow,
                SourceRoleName = sourceRoleName,
                TargetRoleName = targetRoleName,
                Message = message.ReplaceLineEndings()
            });

            // Notify target role.
            Send(conversation!.TargetRole.Organization, ticketId, sourceRoleName, targetRoleName);
            return ticketId;
        }

        /// <summary>
        /// Adds an answer message to an existing ticket and optionally closes the ticket, notifying the target Role.
        /// </summary>
        public static void Answer(Organization org, Guid ticketId, string message, string sourceRoleName, string targetRoleName, bool close)
        {
            if (sourceRoleName == targetRoleName)
                throw new InvalidOperationException("Source and target role names cannot be the same");

            if (!Entries.TryGetValue(ticketId, out var ticket))
                throw new InvalidOperationException($"Ticket with ID '{ticketId}' not found");

            if (ticket.Closed)
                throw new InvalidOperationException($"Ticket with ID '{ticketId}' is closed");

            // Add answer message to ticket.
            ticket.Messages.Add(new TicketMessageModel
            {
                Utc = DateTime.UtcNow,
                SourceRoleName = sourceRoleName,
                TargetRoleName = targetRoleName,
                Message = message.ReplaceLineEndings()
            });
            if (close)
                ticket.Closed = true;

            // Notify target role.
            Send(org, ticketId, sourceRoleName, targetRoleName);
        }

        #region Private Helpers

        /// <summary>
        /// Sends an invoke message to the target Role, including the ticket history and status.
        /// </summary>
        static void Send(Organization org, Guid ticketId, string sourceRoleName, string targetRoleName)
        {
            static TicketModel ReadTicket(Guid ticketId) =>
                Entries.GetValueOrDefault(ticketId) ??
                    throw new InvalidOperationException($"Ticket with ID '{ticketId}' not found");

            var ticket = ReadTicket(ticketId);

            var messageHistory = string.Join(Environment.NewLine, ticket.Messages.Select(m =>
                $"[Begin-Message: From {m.SourceRoleName} to assignee {m.TargetRoleName} ({m.Utc:R})]{Environment.NewLine}{m.Message}{Environment.NewLine}[End-Message]"));
            
            var content = $"Message received from role {sourceRoleName} on ticket {ticketId}"
                + $"{Environment.NewLine}Ticket status: {(ticket.Closed ? "closed" : "open")}"
                + $"{Environment.NewLine}Message history:{Environment.NewLine}{messageHistory}";

            org.AgentInvoke(ticketId, sourceRoleName, targetRoleName, content);
        }

        #endregion
    }
}
