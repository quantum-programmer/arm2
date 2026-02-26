namespace ARM.Services
{
    public class OpcConfig
    {
        public bool Enabled { get; set; } = false; // Включение/выключение OPC сервиса и opc_logger
        public string ServerUrl { get; set; } = "opc.tcp://localhost:4840";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public int RequestTimeout { get; set; } = 60000; // 60 seconds
        public int SamplingInterval { get; set; } = 1000; // 1 second
        public bool UseSecurity { get; set; } = false;
    }
}