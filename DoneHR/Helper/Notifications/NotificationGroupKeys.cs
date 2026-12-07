namespace Helper.Notifications
{
    /// <summary>The keys of the notification groups, shared by the dispatcher and the setting of mandatory groups.</summary>
    public static class NotificationGroupKeys
    {
        public const string AwaitingDecision = "AwaitingDecision";
        public const string RequestDecision = "RequestDecision";
        public const string EscalationAndDelegation = "EscalationAndDelegation";
        public const string Expiry = "Expiry";
        public const string Payslip = "Payslip";
        public const string Appraisal = "Appraisal";
        public const string ChecklistItem = "ChecklistItem";

        public static readonly string[] All =
            [AwaitingDecision, RequestDecision, EscalationAndDelegation, Expiry, Payslip, Appraisal, ChecklistItem];
    }
}
