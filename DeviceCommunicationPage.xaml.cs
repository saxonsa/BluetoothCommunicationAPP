using System.Collections.ObjectModel;
using System.Text;
using Microsoft.Maui.Controls;

namespace BluetoothMauiApp;

public partial class DeviceCommunicationPage : ContentPage
{
    private BluetoothDeviceModel _selectedDevice;
#if ANDROID
    private BluetoothService _bluetoothService;
#elif IOS
    private Platforms.iOS.BluetoothService _bluetoothService;
#endif
    private StringBuilder _receivedData = new StringBuilder();
    private int _sendCount = 0;
    private int _receiveCount = 0;
    private bool _isConnected = false;

    public DeviceCommunicationPage(BluetoothDeviceModel selectedDevice, object bluetoothService)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("开始初始化DeviceCommunicationPage");
            InitializeComponent();
            
            System.Diagnostics.Debug.WriteLine("设置选中设备");
            _selectedDevice = selectedDevice ?? throw new ArgumentNullException(nameof(selectedDevice));
            
            System.Diagnostics.Debug.WriteLine($"设备信息: {_selectedDevice.Name} - {_selectedDevice.Address}");
            
#if ANDROID
            System.Diagnostics.Debug.WriteLine("Android平台: 设置蓝牙服务");
            _bluetoothService = bluetoothService as BluetoothService;
            
            // 订阅数据接收事件而不是创建自己的线程
            if (_bluetoothService != null)
            {
                System.Diagnostics.Debug.WriteLine("订阅Android蓝牙服务事件");
                _bluetoothService.DataReceived += OnDataReceived;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("警告: Android蓝牙服务为null");
            }
#elif IOS
            System.Diagnostics.Debug.WriteLine("iOS平台: 设置蓝牙服务");
            _bluetoothService = bluetoothService as Platforms.iOS.BluetoothService;
            
            // 订阅iOS数据接收事件
            if (_bluetoothService != null)
            {
                System.Diagnostics.Debug.WriteLine("订阅iOS蓝牙服务事件");
                _bluetoothService.DataReceived += OnDataReceived;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("警告: iOS蓝牙服务为null");
            }
#endif
            
            System.Diagnostics.Debug.WriteLine("调用InitializeUI");
            InitializeUI();
            System.Diagnostics.Debug.WriteLine("DeviceCommunicationPage初始化完成");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"DeviceCommunicationPage构造函数异常: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            throw; // 重新抛出异常以便上层处理
        }
    }

    private void OnDataReceived(object sender, byte[] data)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ProcessReceivedData(data);
        });
    }

    private void InitializeUI()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("开始初始化UI");
            
            // 检查UI控件是否已加载
            if (DeviceInfoLabel == null || ConnectionStatusLabel == null || ReconnectButton == null)
            {
                System.Diagnostics.Debug.WriteLine("UI控件未加载，稍后重试");
                Dispatcher.Dispatch(() =>
                {
                    InitializeUI();
                });
                return;
            }
            
            System.Diagnostics.Debug.WriteLine("设置设备信息");
            DeviceInfoLabel.Text = $"{_selectedDevice.DisplayName}\n{_selectedDevice.Address}\n{(_selectedDevice.IsBluetoothLE ? "BLE设备" : "经典蓝牙设备")}";
            
            System.Diagnostics.Debug.WriteLine($"检查配对状态: BondState={_selectedDevice.BondState}, IsBonded={_selectedDevice.IsBonded}");
            
            // 检查当前连接状态
            bool isCurrentlyConnected = false;
#if ANDROID
            if (_bluetoothService is BluetoothService androidService)
            {
                isCurrentlyConnected = androidService.IsConnected && 
                                     androidService.GetConnectedDeviceAddress() == _selectedDevice.Address;
                System.Diagnostics.Debug.WriteLine($"检查连接状态: IsConnected={androidService.IsConnected}, ConnectedDevice={androidService.GetConnectedDeviceAddress()}");
            }
#endif
            
            if (isCurrentlyConnected)
            {
                // 已经连接，可以直接通信
                System.Diagnostics.Debug.WriteLine("设备已连接，可以直接通信");
                _isConnected = true;
                ConnectionStatusLabel.Text = "已连接";
                ConnectionStatusLabel.TextColor = Colors.Green;
                ReconnectButton.IsEnabled = false;
                SendButton.IsEnabled = true;
                System.Diagnostics.Debug.WriteLine($"设备{_selectedDevice.Name}已连接，可以直接通信");
            }
            else if (_selectedDevice.IsBonded)
            {
                // 已配对但未连接，尝试自动连接
                System.Diagnostics.Debug.WriteLine("设备已配对，尝试自动连接...");
                
#if ANDROID
                if (_bluetoothService is BluetoothService androidServiceAuto)
                {
                    bool autoConnected = androidServiceAuto.AutoConnectIfPaired(_selectedDevice.Address);
                    if (autoConnected)
                    {
                        System.Diagnostics.Debug.WriteLine("自动连接成功");
                        _isConnected = true;
                        ConnectionStatusLabel.Text = "已自动连接";
                        ConnectionStatusLabel.TextColor = Colors.Green;
                        ReconnectButton.IsEnabled = false;
                        SendButton.IsEnabled = true;
                    }
                    else
                    {
                        ConnectionStatusLabel.Text = "连接已断开，可重连";
                        ConnectionStatusLabel.TextColor = Colors.Orange;
                        ReconnectButton.IsEnabled = true;
                        ReconnectButton.Text = "重新连接";
                        SendButton.IsEnabled = false;
                    }
                }
                else
#endif
                {
                    ConnectionStatusLabel.Text = "已配对，可连接";
                    ConnectionStatusLabel.TextColor = Colors.Orange;
                    ReconnectButton.IsEnabled = true;
                    ReconnectButton.Text = "连接";
                    SendButton.IsEnabled = false;
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("设备未配对，需要先配对再连接");
                ConnectionStatusLabel.Text = "未配对，请先返回配对";
                ConnectionStatusLabel.TextColor = Colors.Red;
                ReconnectButton.IsEnabled = false;
                ReconnectButton.Text = "需先配对";
                SendButton.IsEnabled = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"InitializeUI异常: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
        }
        
        // 初始化编码选择器
        EncodingPicker.SelectedIndex = 0; // 默认选择UTF-8
        
        // 添加数据格式变化的事件处理
        HexRadio.CheckedChanged += OnDataFormatChanged;
        TextRadio.CheckedChanged += OnDataFormatChanged;
        
        // 初始显示状态
        UpdateEncodingVisibility();
        
        // 在页面加载时显示设备信息
        Title = $"通信 - {_selectedDevice.DisplayName}";
    }
    
    private void OnDataFormatChanged(object sender, CheckedChangedEventArgs e)
    {
        UpdateEncodingVisibility();
    }
    
    private void UpdateEncodingVisibility()
    {
        // 只在文本模式下显示编码选择
        EncodingSelectionLayout.IsVisible = TextRadio.IsChecked;
    }
    
    private Encoding GetSelectedEncoding()
    {
        return EncodingPicker.SelectedIndex switch
        {
            0 => Encoding.UTF8,                           // UTF-8 (推荐)
            1 => GetSafeEncoding("GB2312", Encoding.UTF8), // GB2312 (简体中文)
            2 => GetSafeEncoding("GBK", Encoding.UTF8),     // GBK (扩展中文)
            3 => GetSafeEncoding("Big5", Encoding.UTF8),    // Big5 (繁体中文)
            4 => Encoding.ASCII,                           // ASCII (英文)
            5 => Encoding.Unicode,                         // Unicode (UTF-16)
            _ => Encoding.UTF8                             // 默认UTF-8
        };
    }
    
    private Encoding GetSafeEncoding(string encodingName, Encoding fallback)
    {
        try
        {
            return Encoding.GetEncoding(encodingName);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"编码 {encodingName} 不可用，使用 {fallback.EncodingName}: {ex.Message}");
            return fallback;
        }
    }

    private void StartReceiveThread()
    {
        // 不再需要自己的接收线程，使用BluetoothService的事件
    }

    // 移除旧的ReceiveDataLoop方法，改用事件处理

    private void ProcessReceivedData(byte[] data)
    {
        _receiveCount++;
        
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        string dataString;
        
        System.Diagnostics.Debug.WriteLine($"ProcessReceivedData: 收到 {data.Length} 字节");
        
        if (HexRadio.IsChecked)
        {
            dataString = BitConverter.ToString(data).Replace("-", " ");
        }
        else
        {
            // 使用BluetoothService的智能解码方法
#if ANDROID
            var bluetoothService = _bluetoothService as BluetoothMauiApp.BluetoothService;
            if (bluetoothService != null)
            {
                dataString = bluetoothService.TryDecodeReceivedData(data);
            }
            else
            {
                dataString = TryDecodeDataFallback(data);
            }
#elif IOS
            var bluetoothService = _bluetoothService as Platforms.iOS.BluetoothService;
            if (bluetoothService != null)
            {
                dataString = bluetoothService.TryDecodeReceivedData(data);
            }
            else
            {
                dataString = TryDecodeDataFallback(data);
            }
#else
            dataString = TryDecodeDataFallback(data);
#endif
        }
        
        _receivedData.AppendLine($"[{timestamp}] RX: {dataString}");
        
        // 保持接收数据不超过1000行
        var lines = _receivedData.ToString().Split('\n');
        if (lines.Length > 1000)
        {
            _receivedData.Clear();
            for (int i = lines.Length - 1000; i < lines.Length; i++)
            {
                if (i >= 0 && !string.IsNullOrEmpty(lines[i]))
                {
                    _receivedData.AppendLine(lines[i]);
                }
            }
        }
        
        // 更新UI并滚动到底部
        ReceivedDataLabel.Text = _receivedData.ToString();
        
        // 异步滚动到底部
        Dispatcher.Dispatch(async () =>
        {
            await ReceivedDataScrollView.ScrollToAsync(0, ReceivedDataLabel.Height, false);
        });
        
        UpdateStatistics();
    }
    
    private string TryDecodeDataFallback(byte[] data)
    {
        // 回退到原有的UTF-8解码方式
        try
        {
            string result = Encoding.UTF8.GetString(data).Trim();
            // 如果包含不可打印字符，改用HEX显示
            if (result.Any(c => char.IsControl(c) && c != '\n' && c != '\r' && c != '\t'))
            {
                return $"[HEX] {BitConverter.ToString(data).Replace("-", " ")}";
            }
            return result;
        }
        catch
        {
            return $"[HEX] {BitConverter.ToString(data).Replace("-", " ")}";
        }
    }

    // 重新连接按钮 - 重新建立Socket连接
    private async void OnReconnectClicked(object sender, EventArgs e)
    {
#if ANDROID
        try
        {
            ReconnectButton.IsEnabled = false;
            ConnectionStatusLabel.Text = "正在重新连接...";
            ConnectionStatusLabel.TextColor = Colors.Orange;
            
            if (_bluetoothService != null)
            {
                bool connected = _bluetoothService.ConnectByMacAddress(_selectedDevice.Address);
                
                if (connected)
                {
                    _isConnected = true;
                    ConnectionStatusLabel.Text = "已连接";
                    ConnectionStatusLabel.TextColor = Colors.Green;
                    ReconnectButton.IsEnabled = false;
                    SendButton.IsEnabled = true;
                    
                    await DisplayAlert("成功", "设备重新连接成功!", "确定");
                }
                else
                {
                    ConnectionStatusLabel.Text = "重连失败";
                    ConnectionStatusLabel.TextColor = Colors.Red;
                    ReconnectButton.IsEnabled = true;
                    
                    await DisplayAlert("失败", "无法重新连接到设备，请检查设备是否可用", "确定");
                }
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusLabel.Text = "连接错误";
            ConnectionStatusLabel.TextColor = Colors.Red;
            ReconnectButton.IsEnabled = true;
            await DisplayAlert("错误", $"重新连接过程中发生错误: {ex.Message}", "确定");
        }
#elif IOS
        try
        {
            ReconnectButton.IsEnabled = false;
            ConnectionStatusLabel.Text = "正在重新连接...";
            ConnectionStatusLabel.TextColor = Colors.Orange;
            
            if (_bluetoothService != null)
            {
#if ANDROID
                // Android平台直接使用BluetoothDeviceModel的Device属性
                bool connected = await _bluetoothService.ConnectToDevice(_selectedDevice.Device);
#elif IOS
                // iOS使用IOSDevice属性
                bool connected = await _bluetoothService.ConnectToDevice(_selectedDevice.IOSDevice);
#else
                bool connected = false;
#endif
                
                if (connected)
                {
                    _isConnected = true;
                    ConnectionStatusLabel.Text = "已连接";
                    ConnectionStatusLabel.TextColor = Colors.Green;
                    ReconnectButton.IsEnabled = false;
                    SendButton.IsEnabled = true;
                    
                    await DisplayAlert("成功", "设备重新连接成功!", "确定");
                }
                else
                {
                    ConnectionStatusLabel.Text = "重连失败";
                    ConnectionStatusLabel.TextColor = Colors.Red;
                    ReconnectButton.IsEnabled = true;
                    
                    await DisplayAlert("失败", "无法重新连接到设备，请检查设备是否可用", "确定");
                }
            }
        }
        catch (Exception ex)
        {
            ConnectionStatusLabel.Text = "连接异常";
            ConnectionStatusLabel.TextColor = Colors.Red;
            ReconnectButton.IsEnabled = true;
            
            await DisplayAlert("错误", $"重新连接异常: {ex.Message}", "确定");
        }
#else
        await DisplayAlert("提示", "蓝牙连接仅在Android和iOS平台支持", "确定");
#endif
    }

    // 取消配对按钮 - 完全解除设备配对关系
    private async void OnUnpairClicked(object sender, EventArgs e)
    {
        try
        {
            // 显示确认对话框
            bool confirmUnpair = await DisplayAlert("确认取消配对", 
                $"确定要取消与 {_selectedDevice.DisplayName} 的配对吗？\n\n" +
                "取消配对后：\n" +
                "• 设备连接将被断开\n" +
                "• 配对关系将被删除\n" +
                "• 需要重新配对才能连接", 
                "确定取消", "取消");
                
            if (!confirmUnpair)
            {
                return;
            }

#if ANDROID
            if (_bluetoothService is BluetoothService androidService)
            {
                // 先记录当前配对状态
                bool wasInitiallyPaired = _selectedDevice.IsBonded;
                
                // 尝试取消配对
                bool unpairSuccess = androidService.UnpairDevice(_selectedDevice.Address);
                
                // 等待一下让系统处理
                await Task.Delay(2000);
                
                // 重新检查配对状态（通过刷新设备信息）
                bool isStillPaired = false;
                try 
                {
#if ANDROID
                    if (_selectedDevice.Device != null)
                    {
                        isStillPaired = _selectedDevice.Device.BondState == Android.Bluetooth.Bond.Bonded;
                    }
#endif
                }
                catch 
                {
                    isStillPaired = false;
                }
                
                // 判断是否真正取消配对成功
                bool actuallyUnpaired = wasInitiallyPaired && !isStillPaired;
                
                if (actuallyUnpaired || unpairSuccess)
                {
                    _isConnected = false;
                    ConnectionStatusLabel.Text = "已取消配对";
                    ConnectionStatusLabel.TextColor = Colors.Red;
                    ReconnectButton.IsEnabled = false;
                    ReconnectButton.Text = "需重新配对";
                    UnpairButton.IsEnabled = false;
                    SendButton.IsEnabled = false;
                    
                    await DisplayAlert("取消配对成功", 
                        $"已成功取消与 {_selectedDevice.DisplayName} 的配对\n请返回扫描页面重新配对设备", 
                        "确定");
                }
                else
                {
                    await DisplayAlert("取消配对", 
                        $"取消配对操作已执行，但可能需要手动确认：\n\n" +
                        "• 请检查系统蓝牙设置中的配对列表\n" +
                        "• 如果设备仍在配对列表中，请手动删除\n" +
                        "• 某些设备需要在系统设置中手动取消配对", 
                        "确定");
                }
            }
            else
            {
                await DisplayAlert("错误", "蓝牙服务未初始化", "确定");
            }
#elif IOS
            // iOS需要用户手动在设置中取消配对
            await DisplayAlert("iOS取消配对", 
                "iOS平台需要手动取消配对：\n\n" +
                "1. 打开iOS设置 → 蓝牙\n" +
                "2. 找到已配对的设备\n" +
                "3. 点击设备名称旁边的 ⓘ 图标\n" +
                "4. 选择'忽略此设备'\n" +
                "5. 确认删除配对", 
                "我知道了");
#else
            await DisplayAlert("提示", "取消配对功能仅在Android和iOS平台支持", "确定");
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("错误", $"取消配对过程中发生错误: {ex.Message}", "确定");
        }
    }

    private async void OnSendClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SendDataEntry.Text))
        {
            await DisplayAlert("提示", "请输入要发送的数据", "确定");
            return;
        }
        
        await SendData(SendDataEntry.Text);
        SendDataEntry.Text = "";
    }

    private async void OnQuickSendClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            await SendData(button.Text);
        }
    }

    private async void OnDebugClicked(object sender, EventArgs e)
    {
        try
        {
            // 测试各种编码的中文字符
            var testTexts = new[] { "你好", "测试中文", "Hello World", "测试123" };
            
            // 安全地创建编码列表
            var encodings = new List<(Encoding encoding, string name)>();
            encodings.Add((Encoding.UTF8, "UTF-8"));
            encodings.Add((Encoding.ASCII, "ASCII"));
            encodings.Add((Encoding.Unicode, "Unicode"));
            
            try { encodings.Add((Encoding.GetEncoding("GB2312"), "GB2312")); } 
            catch { encodings.Add((Encoding.UTF8, "GB2312 (不可用)")); }
            
            try { encodings.Add((Encoding.GetEncoding("GBK"), "GBK")); } 
            catch { encodings.Add((Encoding.UTF8, "GBK (不可用)")); }
            
            try { encodings.Add((Encoding.GetEncoding("Big5"), "Big5")); } 
            catch { encodings.Add((Encoding.UTF8, "Big5 (不可用)")); }

            var result = new StringBuilder("=== 编码测试结果 ===\n");
            
            foreach (var text in testTexts)
            {
                result.AppendLine($"\n文本: {text}");
                foreach (var (encoding, name) in encodings)
                {
                    try
                    {
                        var bytes = encoding.GetBytes(text);
                        var hex = BitConverter.ToString(bytes).Replace("-", " ");
                        var decoded = encoding.GetString(bytes);
                        
                        result.AppendLine($"  {name}:");
                        result.AppendLine($"    字节: {hex}");
                        result.AppendLine($"    解码: {decoded}");
                        result.AppendLine($"    字节数: {bytes.Length}");
                    }
                    catch (Exception ex)
                    {
                        result.AppendLine($"  {name}: 失败 - {ex.Message}");
                    }
                }
            }
            
            // 显示在接收区域
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            _receivedData.AppendLine($"[{timestamp}] DEBUG:\n{result}");
            
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ReceivedDataLabel.Text = _receivedData.ToString();
                ReceivedDataScrollView.ScrollToAsync(0, ReceivedDataLabel.Height, false);
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("调试错误", ex.Message, "确定");
        }
    }

    private async Task SendData(string data)
    {
#if ANDROID || IOS
        try
        {
            if (!_isConnected || _bluetoothService == null)
            {
                await DisplayAlert("错误", "设备未连接", "确定");
                return;
            }
            
            byte[] dataBytes;
            
            if (HexRadio.IsChecked)
            {
                // HEX格式
                data = data.Trim();
                if (data.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    data = data[2..]; // 去掉0x前缀
                }
                
                try
                {
                    // 清理输入：移除空格、连字符等
                    data = data.Replace(" ", "").Replace("-", "").Replace(":", "");
                    
                    if (string.IsNullOrEmpty(data))
                    {
                        await DisplayAlert("错误", "HEX数据为空", "确定");
                        return;
                    }
                    
                    // 确保长度为偶数
                    if (data.Length % 2 != 0)
                    {
                        data = "0" + data; // 补零
                    }
                    
                    dataBytes = new byte[data.Length / 2];
                    for (int i = 0; i < dataBytes.Length; i++)
                    {
                        dataBytes[i] = Convert.ToByte(data.Substring(i * 2, 2), 16);
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("错误", $"无效的HEX格式: {ex.Message}", "确定");
                    return;
                }
            }
            else
            {
                // 文本格式 - 使用用户选择的编码
                var selectedEncoding = GetSelectedEncoding();
                dataBytes = selectedEncoding.GetBytes(data);
                
                System.Diagnostics.Debug.WriteLine($"使用编码 {selectedEncoding.EncodingName} 发送文本: {data}");
                System.Diagnostics.Debug.WriteLine($"编码后的字节: {BitConverter.ToString(dataBytes)}");
            }
            
            _bluetoothService.SendData(dataBytes);
            _sendCount++;
            
            // 显示发送的数据
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string dataString;
            
            if (HexRadio.IsChecked) 
            {
                dataString = BitConverter.ToString(dataBytes).Replace("-", " ");
            }
            else
            {
                // 显示发送的文本，包含编码信息
                var selectedEncoding = GetSelectedEncoding();
                dataString = $"[{selectedEncoding.EncodingName}] {selectedEncoding.GetString(dataBytes)}";
            }
                
            _receivedData.AppendLine($"[{timestamp}] TX: {dataString}");
            
            // 滚动到底部
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ReceivedDataLabel.Text = _receivedData.ToString();
                ReceivedDataScrollView.ScrollToAsync(0, ReceivedDataLabel.Height, false);
            });
            
            UpdateStatistics();
        }
        catch (Exception ex)
        {
            await DisplayAlert("错误", $"发送数据失败: {ex.Message}", "确定");
        }
#else
        await DisplayAlert("提示", "蓝牙功能仅在Android和iOS平台支持", "确定");
#endif
    }

    private void OnClearReceiveClicked(object sender, EventArgs e)
    {
        _receivedData.Clear();
        ReceivedDataLabel.Text = "接收数据已清空...";
        _sendCount = 0;
        _receiveCount = 0;
        UpdateStatistics();
    }

    private void UpdateStatistics()
    {
        SendCountLabel.Text = $"发送: {_sendCount}";
        ReceiveCountLabel.Text = $"接收: {_receiveCount}";
        LastActivityLabel.Text = $"最后活动: {DateTime.Now:HH:mm:ss}";
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
#if ANDROID
        // 取消订阅数据接收事件
        if (_bluetoothService != null)
        {
            _bluetoothService.DataReceived -= OnDataReceived;
        }
#endif
    }
}