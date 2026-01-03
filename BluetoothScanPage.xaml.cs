using System.Collections.ObjectModel;
using System.Globalization;
using System.ComponentModel;
using Microsoft.Maui.Controls;

namespace BluetoothMauiApp;

// 值转换器：配对状态到边框颜色
public class BondedToBorderColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isBonded)
        {
            return isBonded ? Colors.Green : Colors.LightGray;
        }
        return Colors.LightGray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

// 值转换器：配对状态到文本颜色
public class BondedToTextColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool isBonded)
        {
            return isBonded ? Colors.Green : Colors.Gray;
        }
        return Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public partial class BluetoothScanPage : ContentPage
{
#if ANDROID
    private BluetoothService _bluetoothService;
#elif IOS
    private Platforms.iOS.BluetoothService _bluetoothService;
#endif
    public ObservableCollection<BluetoothDeviceModel> DiscoveredDevices { get; set; }

    public BluetoothScanPage()
    {
        InitializeComponent();
        
        DiscoveredDevices = new ObservableCollection<BluetoothDeviceModel>();
        DeviceCollectionView.ItemsSource = DiscoveredDevices;
        
#if !ANDROID && !IOS
        // 在非移动平台上禁用功能
        ScanButton.IsEnabled = false;
        StatusLabel.Text = "蓝牙扫描仅在移动平台支持";
#endif
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        // 刷新设备配对状态
        RefreshDeviceBondStates();
        
#if ANDROID
        // 延迟初始化BluetoothService，避免在构造函数中执行耗时操作
        if (_bluetoothService == null)
        {
            Task.Run(() =>
            {
                try
                {
                    _bluetoothService = new BluetoothService();
                    var isInitialized = _bluetoothService.Initialize();
                    
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (isInitialized)
                        {
                            // 订阅事件
                            _bluetoothService.DeviceDiscovered += OnDeviceDiscovered;
                            _bluetoothService.ScanStarted += OnScanStarted;
                            _bluetoothService.ScanCompleted += OnScanCompleted;
                            _bluetoothService.DeviceBondStateChanged += OnDeviceBondStateChanged;
                            
                            StatusLabel.Text = "蓝牙已就绪，点击'开始扫描'搜索设备";
                            ScanButton.IsEnabled = true;
                        }
                        else
                        {
                            StatusLabel.Text = "蓝牙未启用，请先开启蓝牙";
                            ScanButton.IsEnabled = false;
                        }
                    });
                }
                catch (Exception ex)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        StatusLabel.Text = $"蓝牙初始化失败: {ex.Message}";
                        ScanButton.IsEnabled = false;
                    });
                }
            });
        }
#elif IOS
        // iOS蓝牙服务初始化 - 必须在主线程
        if (_bluetoothService == null)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("开始在主线程创建iOS蓝牙服务");
                _bluetoothService = new Platforms.iOS.BluetoothService();
                
                // 订阅事件
                _bluetoothService.DeviceDiscovered += OnDeviceDiscovered_iOS;
                _bluetoothService.ScanStarted += OnScanStarted_iOS;
                _bluetoothService.ScanCompleted += OnScanCompleted_iOS;
                
                StatusLabel.Text = "iOS蓝牙服务已就绪，点击'开始扫描'搜索BLE设备";
                ScanButton.IsEnabled = true;
                System.Diagnostics.Debug.WriteLine("iOS蓝牙服务初始化完成");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"iOS蓝牙服务初始化失败: {ex.Message}");
                StatusLabel.Text = $"蓝牙初始化失败: {ex.Message}";
                ScanButton.IsEnabled = false;
            }
        }
#else
        StatusLabel.Text = "蓝牙扫描仅在移动平台支持";
#endif
    }
    
    // 刷新设备配对状态
    private void RefreshDeviceBondStates()
    {
        try
        {
            if (DiscoveredDevices.Count == 0) return;
            
            System.Diagnostics.Debug.WriteLine("刷新设备配对状态...");
            bool anyStateChanged = false;
            
#if ANDROID
            // Android平台：检查设备的实际配对状态
            foreach (var deviceModel in DiscoveredDevices.ToList())
            {
                if (deviceModel.Device != null)
                {
                    var currentBondState = GetBondStateText(deviceModel.Device.BondState);
                    if (deviceModel.BondState != currentBondState)
                    {
                        deviceModel.BondState = currentBondState;
                        anyStateChanged = true;
                        System.Diagnostics.Debug.WriteLine($"更新设备配对状态: {deviceModel.Address} -> {currentBondState}");
                        
                        // 触发UI更新
                        var index = DiscoveredDevices.IndexOf(deviceModel);
                        if (index >= 0)
                        {
                            DiscoveredDevices.RemoveAt(index);
                            DiscoveredDevices.Insert(index, deviceModel);
                        }
                    }
                }
            }
#endif
            
            if (anyStateChanged)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // 更新状态标签
                    var bondedCount = DiscoveredDevices.Count(d => d.IsBonded);
                    var totalCount = DiscoveredDevices.Count;
#if ANDROID
                    StatusLabel.Text = $"发现 {totalCount} 个设备 (已配对: {bondedCount})";
#elif IOS
                    var bleCount = DiscoveredDevices.Count(d => d.IsBluetoothLE);
                    var classicCount = DiscoveredDevices.Count(d => !d.IsBluetoothLE);
                    StatusLabel.Text = $"发现设备: BLE({bleCount}) + 经典蓝牙({classicCount}) = 总数{totalCount} (已配对: {bondedCount})";
#endif
                });
                
                System.Diagnostics.Debug.WriteLine("设备配对状态刷新完成");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"刷新设备配对状态失败: {ex.Message}");
        }
    }
    
    private async void OnScanButtonClicked(object sender, EventArgs e)
    {
#if ANDROID
        if (_bluetoothService == null)
        {
            StatusLabel.Text = "蓝牙服务未初始化，请稍等...";
            return;
        }

        // 检查蓝牙权限
        var hasPermission = await CheckBluetoothPermissions();
        if (!hasPermission)
        {
            StatusLabel.Text = "需要蓝牙权限才能扫描设备";
            return;
        }

        DiscoveredDevices.Clear();
        StatusLabel.Text = "正在扫描蓝牙设备...";
        
        ScanButton.IsEnabled = false;
        StopScanButton.IsEnabled = true;
        ScanningIndicator.IsVisible = true;
        ScanningIndicator.IsRunning = true;
        
        try
        {
            await _bluetoothService.StartScanAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"扫描失败: {ex.Message}";
            ScanButton.IsEnabled = true;
            StopScanButton.IsEnabled = false;
            ScanningIndicator.IsVisible = false;
            ScanningIndicator.IsRunning = false;
        }
#elif IOS
        if (_bluetoothService == null)
        {
            StatusLabel.Text = "蓝牙服务未初始化，请稍等...";
            return;
        }

        // 检查蓝牙权限
        var hasPermission = await CheckBluetoothPermissions();
        if (!hasPermission)
        {
            StatusLabel.Text = "需要蓝牙权限才能扫描设备";
            return;
        }

        DiscoveredDevices.Clear();
        StatusLabel.Text = "正在扫描蓝牙低功耗设备...";
        
        ScanButton.IsEnabled = false;
        StopScanButton.IsEnabled = true;
        ScanningIndicator.IsVisible = true;
        ScanningIndicator.IsRunning = true;
        
        try
        {
            await _bluetoothService.StartScanAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"扫描失败: {ex.Message}";
            ScanButton.IsEnabled = true;
            StopScanButton.IsEnabled = false;
            ScanningIndicator.IsVisible = false;
            ScanningIndicator.IsRunning = false;
        }
#else
        StatusLabel.Text = "蓝牙扫描仅在Android和iOS平台支持";
#endif
    }

    private void OnStopScanButtonClicked(object sender, EventArgs e)
    {
#if ANDROID
        if (_bluetoothService == null)
        {
            return;
        }

        _bluetoothService.StopScan();
        
        ScanButton.IsEnabled = true;
        StopScanButton.IsEnabled = false;
        ScanningIndicator.IsVisible = false;
        ScanningIndicator.IsRunning = false;
        
        StatusLabel.Text = $"扫描停止，共发现 {DiscoveredDevices.Count} 个设备";
#elif IOS
        if (_bluetoothService == null)
        {
            return;
        }

        _bluetoothService.StopScan();
        
        ScanButton.IsEnabled = true;
        StopScanButton.IsEnabled = false;
        ScanningIndicator.IsVisible = false;
        ScanningIndicator.IsRunning = false;
        
        StatusLabel.Text = $"扫描停止，共发现 {DiscoveredDevices.Count} 个设备";
#else
        StatusLabel.Text = "蓝牙扫描仅在Android和iOS平台支持";
#endif
    }

#if ANDROID
    private void OnDeviceDiscovered(object sender, Android.Bluetooth.BluetoothDevice device)
    {
        System.Diagnostics.Debug.WriteLine($"页面接收到设备: {device.Name ?? "未知"} - {device.Address}");
        
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var deviceModel = new BluetoothDeviceModel
            {
                Name = string.IsNullOrEmpty(device.Name) ? "未知设备" : device.Name,
                Address = device.Address,
                BondState = GetBondStateText(device.BondState),
                IsBluetoothLE = GetDeviceType(device).IsLE,
                DeviceType = GetDeviceType(device).TypeName,
                Device = device
            };

            // 检查是否已存在
            var existing = DiscoveredDevices.FirstOrDefault(d => d.Address == deviceModel.Address);
            if (existing == null)
            {
                DiscoveredDevices.Add(deviceModel);
                System.Diagnostics.Debug.WriteLine($"添加设备到UI列表: {deviceModel.DisplayName} ({deviceModel.DeviceType}) - 总数: {DiscoveredDevices.Count}");
            }
            else
            {
                // 更新已存在设备的配对状态和其他信息
                bool stateChanged = false;
                if (existing.BondState != deviceModel.BondState)
                {
                    existing.BondState = deviceModel.BondState;
                    stateChanged = true;
                    System.Diagnostics.Debug.WriteLine($"更新设备配对状态: {existing.Address} -> {existing.BondState}");
                }
                
                if (existing.Name != deviceModel.Name && !string.IsNullOrEmpty(deviceModel.Name) && deviceModel.Name != "未知设备")
                {
                    existing.Name = deviceModel.Name;
                    stateChanged = true;
                    System.Diagnostics.Debug.WriteLine($"更新设备名称: {existing.Address} -> {existing.Name}");
                }
                
                if (stateChanged)
                {
                    // 触发UI更新 - 需要重新设置设备到列表中以触发绑定更新
                    var index = DiscoveredDevices.IndexOf(existing);
                    if (index >= 0)
                    {
                        DiscoveredDevices.RemoveAt(index);
                        DiscoveredDevices.Insert(index, existing);
                        System.Diagnostics.Debug.WriteLine($"触发设备状态UI更新: {existing.DisplayName}");
                    }
                }
            }
            
            // 更新状态标签
            var bondedCount = DiscoveredDevices.Count(d => d.IsBonded);
            var totalCount = DiscoveredDevices.Count;
            StatusLabel.Text = $"发现 {totalCount} 个设备 (已配对: {bondedCount})";
        });
    }

    private void OnScanStarted(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("UI接收到扫描开始事件");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = "开始扫描蓝牙设备...";
        });
    }

    private void OnScanCompleted(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"UI接收到扫描完成事件，当前设备数: {DiscoveredDevices.Count}");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ScanButton.IsEnabled = true;
            StopScanButton.IsEnabled = false;
            ScanningIndicator.IsVisible = false;
            ScanningIndicator.IsRunning = false;
            
            StatusLabel.Text = $"扫描完成，共发现 {DiscoveredDevices.Count} 个设备";
        });
    }
    
    private void OnDeviceBondStateChanged(object sender, Android.Bluetooth.BluetoothDevice device)
    {
        System.Diagnostics.Debug.WriteLine($"页面接收到配对状态变化: {device.Name ?? device.Address} -> {device.BondState}");
        
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // 查找并更新对应设备的配对状态
            var existingDevice = DiscoveredDevices.FirstOrDefault(d => d.Address == device.Address);
            if (existingDevice != null)
            {
                var newBondState = GetBondStateText(device.BondState);
                if (existingDevice.BondState != newBondState)
                {
                    System.Diagnostics.Debug.WriteLine($"实时更新设备配对状态: {existingDevice.Address} -> {newBondState}");
                    
                    // 直接更新属性，INotifyPropertyChanged会自动通知UI
                    existingDevice.BondState = newBondState;
                    
                    // 同时更新设备名称（如果有新信息）
                    if (!string.IsNullOrEmpty(device.Name) && device.Name != "未知设备" && existingDevice.Name != device.Name)
                    {
                        existingDevice.Name = device.Name;
                        System.Diagnostics.Debug.WriteLine($"同时更新设备名称: {existingDevice.Address} -> {device.Name}");
                    }
                    
                    // 更新状态标签
                    var bondedCount = DiscoveredDevices.Count(d => d.IsBonded);
                    var totalCount = DiscoveredDevices.Count;
                    StatusLabel.Text = $"发现 {totalCount} 个设备 (已配对: {bondedCount})";
                }
            }
            else
            {
                // 如果设备不在列表中，可能是新配对的设备，添加到列表
                System.Diagnostics.Debug.WriteLine($"配对状态变化的设备不在列表中，尝试添加: {device.Address}");
                var deviceModel = new BluetoothDeviceModel
                {
                    Name = string.IsNullOrEmpty(device.Name) ? "未知设备" : device.Name,
                    Address = device.Address,
                    BondState = GetBondStateText(device.BondState),
                    IsBluetoothLE = GetDeviceType(device).IsLE,
                    DeviceType = GetDeviceType(device).TypeName,
                    Device = device
                };
                
                DiscoveredDevices.Add(deviceModel);
                
                // 更新状态标签
                var bondedCount = DiscoveredDevices.Count(d => d.IsBonded);
                var totalCount = DiscoveredDevices.Count;
                StatusLabel.Text = $"发现 {totalCount} 个设备 (已配对: {bondedCount})";
            }
        });
    }
#endif

#if IOS
    private void OnDeviceDiscovered_iOS(object sender, BluetoothMauiApp.Platforms.iOS.BluetoothDevice device)
    {
        System.Diagnostics.Debug.WriteLine($"iOS页面接收到设备: {device.Name ?? "未知"} - {device.Address}");
        System.Diagnostics.Debug.WriteLine($"  设备类型: IsBluetoothLE={device.IsBluetoothLE}, DeviceType={device.DeviceType}");
        
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var deviceModel = new BluetoothDeviceModel
            {
                Name = string.IsNullOrEmpty(device.Name) ? "未知设备" : device.Name,
                Address = device.Address,
                BondState = device.BondState ?? "未连接",
                IsBluetoothLE = device.IsBluetoothLE, // 使用实际的设备类型标识
                DeviceType = device.DeviceType ?? (device.IsBluetoothLE ? "BLE设备" : "经典蓝牙设备"),
                IOSDevice = device
            };

            // 特殊处理提示设备
            if (device.Id?.StartsWith("hint-") == true)
            {
                deviceModel.BondState = "⚠️ 需手动配对";
                deviceModel.DeviceType = $"💡 {deviceModel.DeviceType}";
                System.Diagnostics.Debug.WriteLine($"  这是提示设备，需要用户手动配对: {deviceModel.Name}");
            }

            System.Diagnostics.Debug.WriteLine($"  UI设备模型: IsBluetoothLE={deviceModel.IsBluetoothLE}, DeviceType={deviceModel.DeviceType}");

            // 检查是否已存在
            var existing = DiscoveredDevices.FirstOrDefault(d => d.Address == deviceModel.Address);
            if (existing == null)
            {
                DiscoveredDevices.Add(deviceModel);
                System.Diagnostics.Debug.WriteLine($"添加iOS设备到UI列表: {deviceModel.DisplayName} - 总数: {DiscoveredDevices.Count}");
            }
            else
            {
                // 更新已存在设备的状态信息
                bool stateChanged = false;
                if (existing.BondState != deviceModel.BondState)
                {
                    existing.BondState = deviceModel.BondState;
                    stateChanged = true;
                    System.Diagnostics.Debug.WriteLine($"更新iOS设备配对状态: {existing.Address} -> {existing.BondState}");
                }
                
                if (existing.Name != deviceModel.Name && !string.IsNullOrEmpty(deviceModel.Name) && deviceModel.Name != "未知设备")
                {
                    existing.Name = deviceModel.Name;
                    stateChanged = true;
                    System.Diagnostics.Debug.WriteLine($"更新iOS设备名称: {existing.Address} -> {existing.Name}");
                }
                
                if (stateChanged)
                {
                    // 触发UI更新
                    var index = DiscoveredDevices.IndexOf(existing);
                    if (index >= 0)
                    {
                        DiscoveredDevices.RemoveAt(index);
                        DiscoveredDevices.Insert(index, existing);
                        System.Diagnostics.Debug.WriteLine($"触发iOS设备状态UI更新: {existing.DisplayName}");
                    }
                }
            }
            
            // 更新状态标签
            var bleCount = DiscoveredDevices.Count(d => d.IsBluetoothLE);
            var classicCount = DiscoveredDevices.Count(d => !d.IsBluetoothLE);
            var bondedCount = DiscoveredDevices.Count(d => d.IsBonded);
            StatusLabel.Text = $"发现设备: BLE({bleCount}) + 经典蓝牙({classicCount}) = 总数{DiscoveredDevices.Count} (已配对: {bondedCount})";
        });
    }

    private void OnScanStarted_iOS(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("iOS UI接收到扫描开始事件");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = "开始扫描蓝牙低功耗设备...";
        });
    }

    private void OnScanCompleted_iOS(object sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"iOS UI接收到扫描完成事件，当前设备数: {DiscoveredDevices.Count}");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ScanButton.IsEnabled = true;
            StopScanButton.IsEnabled = false;
            ScanningIndicator.IsVisible = false;
            ScanningIndicator.IsRunning = false;
            
            StatusLabel.Text = $"扫描完成，共发现 {DiscoveredDevices.Count} 个BLE设备";
        });
    }
#endif

    private async void OnDeviceSelected(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"设备选择事件触发，选中项数量: {e.CurrentSelection?.Count ?? 0}");
            
            if (e.CurrentSelection?.FirstOrDefault() is BluetoothDeviceModel selectedDevice)
            {
                System.Diagnostics.Debug.WriteLine($"选中设备: {selectedDevice.DisplayName} - {selectedDevice.Address}");
                
                var deviceInfo = selectedDevice.IsBluetoothLE ? "BLE设备" : "经典蓝牙设备";
                SelectedDeviceLabel.Text = $"已选择: {selectedDevice.DisplayName} ({selectedDevice.Address}) - {deviceInfo}";
                
                System.Diagnostics.Debug.WriteLine("显示连接确认对话框");
                
                // 显示确认对话框
                bool connect = await DisplayAlert("连接设备", 
                    $"是否连接到 {selectedDevice.DisplayName}？\n地址: {selectedDevice.Address}\n类型: {deviceInfo}", 
                    "连接", "取消");
                    
                System.Diagnostics.Debug.WriteLine($"用户选择: {(connect ? "连接" : "取消")}");
                    
                if (connect)
                {
#if ANDROID
                    try
                    {
                        System.Diagnostics.Debug.WriteLine("停止扫描并准备导航");
                        
                        // 停止扫描
                        _bluetoothService?.StopScan();
                        
                        // 创建通信页面
                        System.Diagnostics.Debug.WriteLine("创建DeviceCommunicationPage");
                        var communicationPage = new DeviceCommunicationPage(selectedDevice, _bluetoothService);
                        
                        // 导航到通信页面
                        System.Diagnostics.Debug.WriteLine("导航到通信页面");
                        await Navigation.PushAsync(communicationPage);
                        
                        System.Diagnostics.Debug.WriteLine("导航完成");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"导航失败: {ex.Message}");
                        await DisplayAlert("错误", $"无法打开通信页面: {ex.Message}", "确定");
                    }
#else
                    await DisplayAlert("提示", "蓝牙连接仅在Android和iOS平台支持", "确定");
#endif
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("没有选中任何设备");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnDeviceSelected异常: {ex.Message}");
            await DisplayAlert("错误", $"处理设备选择时出错: {ex.Message}", "确定");
        }
    }

    // 新的设备项点击处理 - 统一处理配对和进入通信
    private async void OnDeviceItemTapped(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("设备项被点击");
            
            if (sender is not Element element || element.BindingContext is not BluetoothDeviceModel selectedDevice)
            {
                System.Diagnostics.Debug.WriteLine("设备项点击参数无效");
                return;
            }
            
            System.Diagnostics.Debug.WriteLine($"点击设备: {selectedDevice.DisplayName} - 配对状态: {selectedDevice.BondState}");
            
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (selectedDevice.IsBonded)
                {
                    // 设备已配对 - 直接进入通信页面
                    await HandleBondedDeviceClick(selectedDevice);
                }
                else
                {
                    // 设备未配对 - 开始配对流程
                    await HandleUnbondedDeviceClick(selectedDevice);
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnDeviceItemTapped异常: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("错误", $"处理设备点击时出错: {ex.Message}", "确定");
            });
        }
    }

    // 处理已配对设备点击 - 直接进入通信
    private async Task HandleBondedDeviceClick(BluetoothDeviceModel device)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"处理已配对设备: {device.DisplayName}");
            
            bool enterChat = await DisplayAlert("进入通信", 
                $"设备 {device.DisplayName} 已配对\n是否进入通信页面？", 
                "进入", "取消");
                
            if (enterChat)
            {
                System.Diagnostics.Debug.WriteLine("用户确认进入通信页面");
                await NavigateToCommunicationPage(device);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("用户取消进入通信页面");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"HandleBondedDeviceClick异常: {ex.Message}");
            await DisplayAlert("错误", $"处理已配对设备时出错: {ex.Message}", "确定");
        }
    }

    // 处理未配对设备点击 - 开始配对
    private async Task HandleUnbondedDeviceClick(BluetoothDeviceModel device)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"处理未配对设备: {device.DisplayName}");
            
#if IOS
            // iOS特殊提示设备处理
            if (device.IOSDevice?.Id?.StartsWith("hint-") == true)
            {
                await DisplayAlert("iOS配对指导", 
                    $"JDY-31-SPP设备需要手动配对\n\n" +
                    $"设备信息：\n" +
                    $"名称: {device.Name}\n" +
                    $"地址: {device.Address}\n\n" +
                    $"配对步骤：\n" +
                    $"1. 打开iOS设置 → 蓝牙\n" +
                    $"2. 确保JDY-31设备处于配对模式\n" +
                    $"3. 在'其他设备'中查找设备\n" +
                    $"4. 点击设备名称进行配对\n" +
                    $"5. 配对成功后返回App重新扫描", 
                    "我知道了");
                return;
            }
#endif
            
            var deviceInfo = device.IsBluetoothLE ? "BLE设备" : "经典蓝牙设备";
            
            // 直接开始配对，无需确认
            System.Diagnostics.Debug.WriteLine($"开始配对未配对设备: {device.DisplayName} ({deviceInfo})");
            await StartPairingProcess(device);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"HandleUnbondedDeviceClick异常: {ex.Message}");
            await DisplayAlert("错误", $"处理未配对设备时出错: {ex.Message}", "确定");
        }
    }

    // 开始配对流程
    private async Task StartPairingProcess(BluetoothDeviceModel device)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"开始配对流程: {device.DisplayName}");
            
#if ANDROID
            if (device.Device != null)
            {
                System.Diagnostics.Debug.WriteLine("Android: 开始设备配对");
                
                // 执行配对（不显示进度对话框，让系统处理）
                bool pairingStarted = device.Device.CreateBond();
                System.Diagnostics.Debug.WriteLine($"配对请求发起结果: {pairingStarted}");
                
                if (pairingStarted)
                {
                    // 配对请求已发起，静默等待配对结果，不显示对话框
                    System.Diagnostics.Debug.WriteLine("配对请求已发起，等待配对结果...");
                    
                    // 启动定时器检查配对状态（静默监控）
                    await MonitorPairingProgress(device, 30); // 等待最多30秒
                }
                else
                {
                    await DisplayAlert("配对失败", "无法发起配对请求，请确保设备处于可配对状态", "确定");
                }
            }
            else
            {
                await DisplayAlert("错误", "无法获取设备信息", "确定");
            }
#elif IOS
            // iOS配对逻辑
            await DisplayAlert("iOS配对", "请在iOS设置中手动配对此设备", "确定");
#else
            await DisplayAlert("提示", "配对功能仅在Android和iOS平台支持", "确定");
#endif
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"StartPairingProcess异常: {ex.Message}");
            await DisplayAlert("配对错误", $"配对过程中出错: {ex.Message}", "确定");
        }
    }

    // 监控配对进度
    private async Task MonitorPairingProgress(BluetoothDeviceModel device, int timeoutSeconds)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"开始监控配对进度: {device.DisplayName}");
            
            var startTime = DateTime.Now;
            var timeout = TimeSpan.FromSeconds(timeoutSeconds);
            
            while (DateTime.Now - startTime < timeout)
            {
                // 等待1秒
                await Task.Delay(1000);
                
                // 刷新配对状态
                RefreshDeviceBondStates();
                
#if ANDROID
                // 检查配对状态
                if (device.Device != null)
                {
                    var currentBondState = device.Device.BondState;
                    System.Diagnostics.Debug.WriteLine($"当前配对状态: {currentBondState}");
                    
                    if (currentBondState == Android.Bluetooth.Bond.Bonded)
                    {
                        // 配对成功，尝试自动建立连接
                        System.Diagnostics.Debug.WriteLine("配对成功！尝试自动连接...");
                        
                        bool autoConnected = false;
                        try
                        {
                            // 尝试自动连接
                            if (_bluetoothService is BluetoothService androidService)
                            {
                                autoConnected = androidService.AutoConnectIfPaired(device.Address);
                                if (autoConnected)
                                {
                                    System.Diagnostics.Debug.WriteLine("配对并自动连接成功！");
                                    // 不显示对话框，直接更新状态
                                }
                                else
                                {
                                    System.Diagnostics.Debug.WriteLine("配对成功但自动连接失败");
                                    // 不显示对话框，配对成功就足够了
                                }
                            }
                        }
                        catch (Exception connEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"自动连接异常: {connEx.Message}");
                            // 配对成功就够了，不显示异常对话框
                        }
                        return;
                    }
                    else if (currentBondState == Android.Bluetooth.Bond.None)
                    {
                        // 配对可能被拒绝或失败
                        var elapsed = DateTime.Now - startTime;
                        if (elapsed.TotalSeconds > 5) // 给用户一些时间响应
                        {
                            System.Diagnostics.Debug.WriteLine("配对可能失败或被拒绝");
                            await DisplayAlert("配对失败", 
                                "设备配对失败，可能原因：\n1. 用户拒绝了配对请求\n2. 设备不在配对模式\n3. 设备已与其他设备配对", 
                                "确定");
                            return;
                        }
                    }
                }
#endif
            }
            
            // 超时
            System.Diagnostics.Debug.WriteLine("配对监控超时");
            await DisplayAlert("配对超时", 
                "配对过程超时，请检查：\n1. 设备是否处于配对模式\n2. 是否已确认配对请求\n3. 设备距离是否合适", 
                "确定");
            
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"MonitorPairingProgress异常: {ex.Message}");
        }
    }

    // 导航到通信页面
    private async Task NavigateToCommunicationPage(BluetoothDeviceModel device)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"导航到通信页面: {device.DisplayName}");
            
            // 停止扫描
            _bluetoothService?.StopScan();
            
            // 验证蓝牙服务
            if (_bluetoothService == null)
            {
                System.Diagnostics.Debug.WriteLine("错误: 蓝牙服务为null");
                await DisplayAlert("错误", "蓝牙服务未初始化", "确定");
                return;
            }
            
            // 创建并导航到通信页面
            System.Diagnostics.Debug.WriteLine("创建DeviceCommunicationPage");
            var communicationPage = new DeviceCommunicationPage(device, _bluetoothService);
            
            System.Diagnostics.Debug.WriteLine("开始导航");
            await Navigation.PushAsync(communicationPage);
            
            System.Diagnostics.Debug.WriteLine("导航完成");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NavigateToCommunicationPage异常: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            await DisplayAlert("导航错误", $"无法打开通信页面: {ex.Message}", "确定");
        }
    }

    // 过时方法 - 现在使用OnDeviceItemTapped统一处理
    [Obsolete("使用OnDeviceItemTapped方法代替")]
    private async void OnConnectButtonClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("连接按钮被点击");
            
            if (sender is Button button && button.CommandParameter is BluetoothDeviceModel selectedDevice)
            {
                System.Diagnostics.Debug.WriteLine($"连接按钮点击: {selectedDevice.DisplayName} - {selectedDevice.Address}");
                System.Diagnostics.Debug.WriteLine($"设备类型: {selectedDevice.DeviceType}, 是否BLE: {selectedDevice.IsBluetoothLE}");
                System.Diagnostics.Debug.WriteLine($"配对状态: {selectedDevice.BondState}, 是否已配对: {selectedDevice.IsBonded}");
                
                // 确保在主线程上执行UI操作
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    // 特殊处理提示设备
#if IOS
                    if (selectedDevice.IOSDevice?.Id?.StartsWith("hint-") == true)
                    {
                        await DisplayAlert("iOS配对指导", 
                            $"JDY-31-SPP设备需要手动配对\n\n" +
                            $"设备信息：\n" +
                            $"名称: {selectedDevice.Name}\n" +
                            $"地址: {selectedDevice.Address}\n\n" +
                            $"配对步骤：\n" +
                            $"1. 打开iOS设置 → 蓝牙\n" +
                            $"2. 确保JDY-31设备处于配对模式\n" +
                            $"3. 在'其他设备'中查找设备\n" +
                            $"4. 点击设备名称进行配对\n" +
                            $"5. 配对成功后返回App重新扫描", 
                            "我知道了");
                        return;
                    }
#endif
                    
                    var deviceInfo = selectedDevice.IsBluetoothLE ? "BLE设备" : "经典蓝牙设备";
                    
                    // 显示确认对话框
                    System.Diagnostics.Debug.WriteLine("显示连接确认对话框");
                    bool connect = await DisplayAlert("连接设备", 
                        $"是否连接到 {selectedDevice.DisplayName}？\n地址: {selectedDevice.Address}\n类型: {deviceInfo}", 
                        "连接", "取消");
                        
                    if (connect)
                    {
                        System.Diagnostics.Debug.WriteLine("用户确认连接");
#if ANDROID
                        try
                        {
                            System.Diagnostics.Debug.WriteLine("Android: 停止扫描并准备导航");
                            
                            // 停止扫描
                            _bluetoothService?.StopScan();
                            
                            System.Diagnostics.Debug.WriteLine("Android: 验证蓝牙服务状态");
                            if (_bluetoothService == null)
                            {
                                System.Diagnostics.Debug.WriteLine("错误: 蓝牙服务为null");
                                await DisplayAlert("错误", "蓝牙服务未初始化", "确定");
                                return;
                            }
                            
                            // 创建通信页面
                            System.Diagnostics.Debug.WriteLine("Android: 创建DeviceCommunicationPage");
                            var communicationPage = new DeviceCommunicationPage(selectedDevice, _bluetoothService);
                            
                            // 导航到通信页面
                            System.Diagnostics.Debug.WriteLine("Android: 导航到通信页面");
                            await Navigation.PushAsync(communicationPage);
                            
                            System.Diagnostics.Debug.WriteLine("Android: 导航完成");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Android导航异常: {ex.Message}");
                            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
                            await DisplayAlert("错误", $"无法打开通信页面: {ex.Message}", "确定");
                        }
#elif IOS
                    try
                    {
                        System.Diagnostics.Debug.WriteLine("iOS: 停止扫描并准备导航");
                        
                        // 停止扫描
                        _bluetoothService?.StopScan();
                        
                        System.Diagnostics.Debug.WriteLine("iOS: 验证蓝牙服务状态");
                        if (_bluetoothService == null)
                        {
                            System.Diagnostics.Debug.WriteLine("错误: iOS蓝牙服务为null");
                            await DisplayAlert("错误", "蓝牙服务未初始化", "确定");
                            return;
                        }
                        
                        // 创建通信页面
                        System.Diagnostics.Debug.WriteLine("iOS: 创建DeviceCommunicationPage");
                        var communicationPage = new DeviceCommunicationPage(selectedDevice, _bluetoothService);
                        
                        // 导航到通信页面
                        System.Diagnostics.Debug.WriteLine("iOS: 导航到通信页面");
                        await Navigation.PushAsync(communicationPage);
                        
                        System.Diagnostics.Debug.WriteLine("iOS: 导航完成");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"iOS导航异常: {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
                        await DisplayAlert("错误", $"无法打开通信页面: {ex.Message}", "确定");
                    }
#else
                        await DisplayAlert("提示", "蓝牙连接仅在Android和iOS平台支持", "确定");
#endif
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("用户取消连接");
                    }
                });
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("连接按钮CommandParameter无效或转换失败");
                if (sender is Button btn)
                {
                    System.Diagnostics.Debug.WriteLine($"Button CommandParameter类型: {btn.CommandParameter?.GetType()?.Name ?? "null"}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnConnectButtonClicked总体异常: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            
            // 确保异常处理也在主线程上
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlert("严重错误", $"连接操作发生异常: {ex.Message}", "确定");
            });
        }
    }

    // 进入聊天按钮点击事件处理器（针对已配对设备）
    // 过时方法 - 现在使用OnDeviceItemTapped统一处理
    [Obsolete("使用OnDeviceItemTapped方法代替")]
    private async void OnChatButtonClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("聊天按钮被点击");
            
            if (sender is Button button && button.CommandParameter is BluetoothDeviceModel deviceModel)
            {
                System.Diagnostics.Debug.WriteLine($"选择设备进入聊天: {deviceModel.Name} ({deviceModel.Address})");
                
#if ANDROID
                if (deviceModel.Device != null)
                {
                    try
                    {
                        // 停止扫描
                        _bluetoothService?.StopScan();
                        
                        // 创建通信页面
                        System.Diagnostics.Debug.WriteLine("创建DeviceCommunicationPage");
                        var communicationPage = new DeviceCommunicationPage(deviceModel, _bluetoothService);
                        
                        // 导航到通信页面
                        System.Diagnostics.Debug.WriteLine("导航到通信页面");
                        await Navigation.PushAsync(communicationPage);
                        
                        System.Diagnostics.Debug.WriteLine("导航完成");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"导航失败: {ex.Message}");
                        await DisplayAlert("错误", $"无法打开通信页面: {ex.Message}", "确定");
                    }
                }
                else
                {
                    await DisplayAlert("错误", "设备信息无效", "确定");
                }
#elif IOS
                if (deviceModel.IOSDevice != null)
                {
                    try
                    {
                        // 停止扫描
                        _bluetoothService?.StopScan();
                        
                        // 创建通信页面
                        System.Diagnostics.Debug.WriteLine("创建iOS DeviceCommunicationPage");
                        var communicationPage = new DeviceCommunicationPage(deviceModel, _bluetoothService);
                        
                        // 导航到通信页面
                        System.Diagnostics.Debug.WriteLine("导航到iOS通信页面");
                        await Navigation.PushAsync(communicationPage);
                        
                        System.Diagnostics.Debug.WriteLine("iOS导航完成");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"iOS导航失败: {ex.Message}");
                        await DisplayAlert("错误", $"无法打开通信页面: {ex.Message}", "确定");
                    }
                }
                else
                {
                    await DisplayAlert("错误", "设备信息无效", "确定");
                }
#else
                await DisplayAlert("提示", "蓝牙连接仅在Android和iOS平台支持", "确定");
#endif
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("聊天按钮CommandParameter无效");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnChatButtonClicked异常: {ex.Message}");
            await DisplayAlert("错误", $"进入聊天时出错: {ex.Message}", "确定");
        }
    }

    // 断开连接按钮点击事件处理器（针对已连接的设备）
    // 过时方法 - 断开功能移至通信页面内处理
    [Obsolete("断开功能移至通信页面内处理")]
    private async void OnDisconnectButtonClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("断开按钮被点击");
            
            if (sender is Button button && button.CommandParameter is BluetoothDeviceModel deviceModel)
            {
                System.Diagnostics.Debug.WriteLine($"断开设备: {deviceModel.Name} ({deviceModel.Address})");
                
#if ANDROID
                if (deviceModel.Device != null)
                {
                    try
                    {
                        // 调用蓝牙服务的断开方法
                        _bluetoothService?.Disconnect();
                        
                        await DisplayAlert("成功", $"已断开与 {deviceModel.DisplayName} 的连接", "确定");
                        
                        System.Diagnostics.Debug.WriteLine("设备断开成功");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"断开连接失败: {ex.Message}");
                        await DisplayAlert("错误", $"断开连接失败: {ex.Message}", "确定");
                    }
                }
                else
                {
                    await DisplayAlert("错误", "设备信息无效", "确定");
                }
#else
                await DisplayAlert("提示", "蓝牙连接仅在Android和iOS平台支持", "确定");
#endif
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("断开按钮CommandParameter无效");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"OnDisconnectButtonClicked异常: {ex.Message}");
            await DisplayAlert("错误", $"断开连接时出错: {ex.Message}", "确定");
        }
    }

#if ANDROID
    private string GetBondStateText(Android.Bluetooth.Bond bondState)
    {
        return bondState switch
        {
            Android.Bluetooth.Bond.Bonded => "已配对",
            Android.Bluetooth.Bond.Bonding => "配对中",
            Android.Bluetooth.Bond.None => "未配对",
            _ => "未知"
        };
    }

    private (bool IsLE, string TypeName) GetDeviceType(Android.Bluetooth.BluetoothDevice device)
    {
        try
        {
            // 检查是否为低功耗蓝牙设备
            bool isLE = false;
            string typeName = "未知";

            // Android API 18+ 才有 Type 属性
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.JellyBeanMr2)
            {
                var deviceType = device.Type;
                switch (deviceType)
                {
                    case Android.Bluetooth.BluetoothDeviceType.Le:
                        isLE = true;
                        typeName = "低功耗设备";
                        break;
                    case Android.Bluetooth.BluetoothDeviceType.Classic:
                        isLE = false;
                        typeName = "经典蓝牙";
                        break;
                    case Android.Bluetooth.BluetoothDeviceType.Dual:
                        // 双模设备，可能是BLE也可能是经典蓝牙
                        isLE = true; // 默认标记为支持BLE
                        typeName = "双模设备";
                        break;
                    default:
                        typeName = "未知类型";
                        break;
                }
            }
            else
            {
                // 旧版本Android，通过其他方式判断
                // 通过设备类获取信息
                var deviceClass = device.BluetoothClass;
                if (deviceClass != null)
                {
                    typeName = GetDeviceClassName(deviceClass);
                }
            }

            return (isLE, typeName);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"获取设备类型失败: {ex.Message}");
            return (false, "检测失败");
        }
    }

    private string GetDeviceClassName(Android.Bluetooth.BluetoothClass deviceClass)
    {
        try
        {
            // 简化实现，直接返回设备类信息
            var majorClass = (int)deviceClass.MajorDeviceClass;
            return majorClass switch
            {
                0x0400 => "音频设备",
                0x0100 => "计算机", 
                0x0200 => "手机",
                0x0300 => "网络设备",
                0x0500 => "外设",
                0x0600 => "影像设备",
                0x0700 => "可穿戴设备",
                0x0800 => "玩具",
                0x0900 => "健康设备",
                _ => $"设备类型({majorClass:X})"
            };
        }
        catch
        {
            return "未知设备";
        }
    }
#endif

    private async Task<bool> CheckBluetoothPermissions()
    {
#if ANDROID
        try
        {
            // 检查位置权限（蓝牙扫描需要）
            var locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (locationStatus != PermissionStatus.Granted)
            {
                locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                if (locationStatus != PermissionStatus.Granted)
                {
                    return false;
                }
            }

            // 使用BluetoothService内置的权限检查
            return _bluetoothService?.CheckBluetoothPermissions() ?? false;
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"权限检查失败: {ex.Message}";
            return false;
        }
#elif IOS
        try
        {
            // iOS的CoreBluetooth会自动处理权限请求
            // 这里只返回true，实际权限检查会在扫描时进行
            return true;
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"iOS权限检查失败: {ex.Message}";
            return false;
        }
#else
        return false;
#endif
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        
#if ANDROID
        // 停止扫描并清理资源
        _bluetoothService?.StopScan();
        
        if (_bluetoothService != null)
        {
            _bluetoothService.DeviceDiscovered -= OnDeviceDiscovered;
            _bluetoothService.ScanStarted -= OnScanStarted;
            _bluetoothService.ScanCompleted -= OnScanCompleted;
            _bluetoothService.DeviceBondStateChanged -= OnDeviceBondStateChanged;
        }
#elif IOS
        // 停止扫描并清理资源
        _bluetoothService?.StopScan();
        
        if (_bluetoothService != null)
        {
            _bluetoothService.DeviceDiscovered -= OnDeviceDiscovered_iOS;
            _bluetoothService.ScanStarted -= OnScanStarted_iOS;
            _bluetoothService.ScanCompleted -= OnScanCompleted_iOS;
        }
#endif
    }
}

// 蓝牙设备模型类
public class BluetoothDeviceModel : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _bondState = string.Empty;
    
    public string Name 
    { 
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }
    
    public string Address { get; set; } = string.Empty;
    
    public string BondState 
    { 
        get => _bondState;
        set
        {
            if (_bondState != value)
            {
                _bondState = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBonded));
                OnPropertyChanged(nameof(IsNotBonded));
            }
        }
    }
    
    public bool IsBluetoothLE { get; set; } = false;
    public string DeviceType { get; set; } = "Unknown";
    
    // 显示用的属性
    public string DisplayName => string.IsNullOrEmpty(Name) ? "未知设备" : Name;
    public string DeviceTypeInfo => IsBluetoothLE ? $"低功耗蓝牙 (BLE) - {DeviceType}" : $"经典蓝牙 - {DeviceType}";
    
    // 配对状态属性
    public bool IsBonded => BondState == "已配对";
    public bool IsNotBonded => BondState != "已配对";
    
#if ANDROID
    public Android.Bluetooth.BluetoothDevice? Device { get; set; }
#elif IOS
    public BluetoothMauiApp.Platforms.iOS.BluetoothDevice? IOSDevice { get; set; }
#else
    public object? Device { get; set; }
#endif

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}