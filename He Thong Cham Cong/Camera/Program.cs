namespace Camera
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Khởi tạo cấu hình ứng dụng WinForms trên .NET 9
            ApplicationConfiguration.Initialize();

            // Khởi chạy ứng dụng với Form chính
            Application.Run(new CameraForm());
        }
    }
}