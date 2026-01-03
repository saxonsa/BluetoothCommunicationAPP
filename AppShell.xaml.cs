namespace BluetoothMauiApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            
            // 注册Tab对应的页面路由（键名自定义）
            Routing.RegisterRoute("DataPage", typeof(DataPage));
            Routing.RegisterRoute("SetPage", typeof(SetPage));
        }
    }
}
