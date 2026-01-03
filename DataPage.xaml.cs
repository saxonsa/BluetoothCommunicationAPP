
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Dispatching;
using Plugin.BLE;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using System;
using System.Collections.ObjectModel;
using static Microsoft.Maui.ApplicationModel.Permissions;


#if ANDROID
using Android.OS;
using Android.App;
#endif
namespace BluetoothMauiApp;

public partial class DataPage : ContentPage
{
#if ANDROID
    private BluetoothService? bluetooth;
#endif
    private bool _isConnected = false;
    // 定义定时器
    private IDispatcherTimer _timer;
    private int _count = 0;
    // 定义颜色变量
    SolidColorBrush ColorsOnLine = new SolidColorBrush(Colors.Green); // 或十六进制颜色：(Color)ColorConverter.ConvertFromString("#FF007ACC")
    SolidColorBrush ColorsOffLine = new SolidColorBrush(Colors.Red); // 或十六进制颜色：(Color)ColorConverter.ConvertFromString("#FF007ACC")

    // 初始化定时器
    private void InitDispatcherTimer()
    {
        // 创建定时器（MAUI内置，自动在UI线程执行）
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1); // 1秒执行一次
        _timer.Tick += Timer_Tick; // 绑定回调
        _timer.Start(); // 启动定时器
    }
    public DataPage()
    {
        InitializeComponent();
        // 初始化蓝牙工具类
#if ANDROID
        bluetooth = new BluetoothService();
#endif
        for (int i = 0; i < 100; i++)
        {
            MauiProgram.Device[i] = i%2;
        }
        InitDispatcherTimer();
    }
    private void OnButtonNetClicked(object sender, EventArgs e)
    {    
        // 可选：获取触发事件的控件（sender）
        if (sender is Button btn)
        {
            switch(btn.Text)
            {
                case "网关1": MauiProgram.网关编号 = 1; break;
                case "网关2": MauiProgram.网关编号 = 2; break;
                case "网关3": MauiProgram.网关编号 = 3; break;
                case "网关4": MauiProgram.网关编号 = 4; break;
                case "网关5": MauiProgram.网关编号 = 5; break;
                case "网关6": MauiProgram.网关编号 = 6; break;
                case "网关7": MauiProgram.网关编号 = 7; break;
                case "网关8": MauiProgram.网关编号 = 8; break;
                case "网关9": MauiProgram.网关编号 = 9; break;
                case "网关10": MauiProgram.网关编号 = 10; break;
                case "网关11": MauiProgram.网关编号 = 11; break;
                case "网关12": MauiProgram.网关编号 = 12; break;
                case "网关13": MauiProgram.网关编号 = 13; break;
                case "网关14": MauiProgram.网关编号 = 14; break;
                case "网关15": MauiProgram.网关编号 = 15; break;
                case "网关16": MauiProgram.网关编号 = 16; break;
                case "网关17": MauiProgram.网关编号 = 17; break;
                case "网关18": MauiProgram.网关编号 = 18; break;
                case "网关19": MauiProgram.网关编号 = 19; break;
                case "网关20": MauiProgram.网关编号 = 20; break;
                case "网关21": MauiProgram.网关编号 = 21; break;
                case "网关22": MauiProgram.网关编号 = 22; break;
                case "网关23": MauiProgram.网关编号 = 23; break;
                case "网关24": MauiProgram.网关编号 = 24; break;
                case "网关25": MauiProgram.网关编号 = 25; break;
                case "网关26": MauiProgram.网关编号 = 26; break;
                case "网关27": MauiProgram.网关编号 = 27; break;
                case "网关28": MauiProgram.网关编号 = 28; break;
                case "网关29": MauiProgram.网关编号 = 29; break;
                case "网关30": MauiProgram.网关编号 = 30; break;
                case "网关31": MauiProgram.网关编号 = 31; break;
                case "网关32": MauiProgram.网关编号 = 32; break;
                case "网关33": MauiProgram.网关编号 = 33; break;
                case "网关34": MauiProgram.网关编号 = 34; break;
                case "网关35": MauiProgram.网关编号 = 35; break;
                case "网关36": MauiProgram.网关编号 = 36; break;
                case "网关37": MauiProgram.网关编号 = 37; break;
                case "网关38": MauiProgram.网关编号 = 38; break;
                case "网关39": MauiProgram.网关编号 = 39; break;
                case "网关40": MauiProgram.网关编号 = 40; break;
                case "网关41": MauiProgram.网关编号 = 41; break;
                case "网关42": MauiProgram.网关编号 = 42; break;
                case "网关43": MauiProgram.网关编号 = 43; break;
                case "网关44": MauiProgram.网关编号 = 44; break;
                case "网关45": MauiProgram.网关编号 = 45; break;
                case "网关46": MauiProgram.网关编号 = 46; break;
                case "网关47": MauiProgram.网关编号 = 47; break;
                case "网关48": MauiProgram.网关编号 = 48; break;
                case "网关49": MauiProgram.网关编号 = 49; break;
                case "网关50": MauiProgram.网关编号 = 50; break;
                case "网关51": MauiProgram.网关编号 = 51; break;
                case "网关52": MauiProgram.网关编号 = 52; break;
                case "网关53": MauiProgram.网关编号 = 53; break;
                case "网关54": MauiProgram.网关编号 = 54; break;
                case "网关55": MauiProgram.网关编号 = 55; break;
                case "网关56": MauiProgram.网关编号 = 56; break;
                case "网关57": MauiProgram.网关编号 = 57; break;
                case "网关58": MauiProgram.网关编号 = 58; break;
                case "网关59": MauiProgram.网关编号 = 59; break;
                case "网关60": MauiProgram.网关编号 = 60; break;
                case "网关61": MauiProgram.网关编号 = 61; break;
                case "网关62": MauiProgram.网关编号 = 62; break;
                case "网关63": MauiProgram.网关编号 = 63; break;
                case "网关64": MauiProgram.网关编号 = 64; break;
                case "网关65": MauiProgram.网关编号 = 65; break;
                case "网关66": MauiProgram.网关编号 = 66; break;
                case "网关67": MauiProgram.网关编号 = 67; break;
                case "网关68": MauiProgram.网关编号 = 68; break;
                case "网关69": MauiProgram.网关编号 = 69; break;
                case "网关70": MauiProgram.网关编号 = 70; break;
                case "网关71": MauiProgram.网关编号 = 71; break;
                case "网关72": MauiProgram.网关编号 = 72; break;
                case "网关73": MauiProgram.网关编号 = 73; break;
                case "网关74": MauiProgram.网关编号 = 74; break;
                case "网关75": MauiProgram.网关编号 = 75; break;
                case "网关76": MauiProgram.网关编号 = 76; break;
                case "网关77": MauiProgram.网关编号 = 77; break;
                case "网关78": MauiProgram.网关编号 = 78; break;
                case "网关79": MauiProgram.网关编号 = 79; break;
                case "网关80": MauiProgram.网关编号 = 80; break;
                case "网关81": MauiProgram.网关编号 = 81; break;
                case "网关82": MauiProgram.网关编号 = 82; break;
                case "网关83": MauiProgram.网关编号 = 83; break;
                case "网关84": MauiProgram.网关编号 = 84; break;
                case "网关85": MauiProgram.网关编号 = 85; break;
                case "网关86": MauiProgram.网关编号 = 86; break;
                case "网关87": MauiProgram.网关编号 = 87; break;
                case "网关88": MauiProgram.网关编号 = 88; break;
                case "网关89": MauiProgram.网关编号 = 89; break;
                case "网关90": MauiProgram.网关编号 = 90; break;
                case "网关91": MauiProgram.网关编号 = 91; break;
                case "网关92": MauiProgram.网关编号 = 92; break;
                case "网关93": MauiProgram.网关编号 = 93; break;
                case "网关94": MauiProgram.网关编号 = 94; break;
                case "网关95": MauiProgram.网关编号 = 95; break;
                case "网关96": MauiProgram.网关编号 = 96; break;
                case "网关97": MauiProgram.网关编号 = 97; break;
                case "网关98": MauiProgram.网关编号 = 98; break;
                case "网关99": MauiProgram.网关编号 = 99; break;
                case "网关100": MauiProgram.网关编号 = 100; break;
            }
            //  Navigation.PushAsync(new SetPage());//打开新界面
            Shell.Current.GoToAsync("//SetPage");
        }
    }

    // 定时器回调（UI线程）
    private void Timer_Tick(object sender, EventArgs e)
    {
        //MainActivity..bluetoothService;
#if ANDROID
        MauiProgram.Device[0]=bluetooth.buffer[0];;
#endif
        myButton1.Background = MauiProgram.Device[0] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton2.Background = MauiProgram.Device[1] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton3.Background = MauiProgram.Device[2] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton4.Background = MauiProgram.Device[3] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton5.Background = MauiProgram.Device[4] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton6.Background = MauiProgram.Device[5] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton7.Background = MauiProgram.Device[6] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton8.Background = MauiProgram.Device[7] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton9.Background = MauiProgram.Device[8] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton10.Background = MauiProgram.Device[9] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton11.Background = MauiProgram.Device[10] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton12.Background = MauiProgram.Device[11] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton13.Background = MauiProgram.Device[12] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton14.Background = MauiProgram.Device[13] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton15.Background = MauiProgram.Device[14] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton16.Background = MauiProgram.Device[15] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton17.Background = MauiProgram.Device[16] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton18.Background = MauiProgram.Device[17] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton19.Background = MauiProgram.Device[18] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton20.Background = MauiProgram.Device[19] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton21.Background = MauiProgram.Device[20] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton22.Background = MauiProgram.Device[21] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton23.Background = MauiProgram.Device[22] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton24.Background = MauiProgram.Device[23] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton25.Background = MauiProgram.Device[24] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton26.Background = MauiProgram.Device[25] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton27.Background = MauiProgram.Device[26] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton28.Background = MauiProgram.Device[27] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton29.Background = MauiProgram.Device[28] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton30.Background = MauiProgram.Device[29] > 0 ? ColorsOnLine : ColorsOffLine;
        myButton31.Background = MauiProgram.Device[30] > 0 ? ColorsOnLine : ColorsOffLine;


    }


}