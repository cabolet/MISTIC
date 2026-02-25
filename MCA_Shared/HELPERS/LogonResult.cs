internal class LogonResult
{
    public bool Success { get; set; }
    public int SecurityLevel { get; set; }
    public string EmailAccount { get; set; } = string.Empty;
    public int ResponseActionID { get; set; }
    public string Message { get; set; } = string.Empty;
}