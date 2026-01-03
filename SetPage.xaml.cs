

namespace BluetoothMauiApp;

public partial class SetPage : ContentPage
{
    // 定义定时器
    private IDispatcherTimer _timer;
    // 初始化定时器
    private void InitDispatcherTimer()
    {
        // 创建定时器（MAUI内置，自动在UI线程执行）
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1); // 1秒执行一次
        _timer.Tick += Timer_Tick; // 绑定回调
        _timer.Start(); // 启动定时器
    }
    // 下拉菜单数据源
    private List<string> _ColorTypes = new List<string>
    {
        "红", "橙", "黄", "绿", "青","蓝","紫","黑"
    };
    public SetPage()
	{
		InitializeComponent();
        InitDispatcherTimer();
        // 绑定数据源到Picker
        ColorPicker.ItemsSource = _ColorTypes;
    }
    private void Timer_Tick(object sender, EventArgs e)
    {
        NetName.Text = "请输入网关"+ MauiProgram.网关编号.ToString()+"的参数!";
        HzSet.Value = 10;
        BrightSet.Value = 10;
    }
    private void OnButtonSetClicked(object sender, EventArgs e)
    {

    }
}