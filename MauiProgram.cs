using Microsoft.Extensions.Logging;
using System.Text;

namespace BluetoothMauiApp
{
    public static class MauiProgram
    {
        public static int[] Device = new int[100];
        public static int 网关编号 = 0;
        public static MauiApp CreateMauiApp()
        {
            // 注册编码提供程序以支持GB2312、GBK、Big5等编码
            try 
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                System.Diagnostics.Debug.WriteLine("全局编码提供程序注册成功");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"全局编码提供程序注册失败: {ex.Message}");
            }

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
