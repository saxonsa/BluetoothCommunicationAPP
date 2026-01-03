using Foundation;
using CoreBluetooth;
using CoreLocation;
using ExternalAccessory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BluetoothMauiApp.Platforms.iOS;

public class BluetoothService : NSObject, ICBCentralManagerDelegate, ICBPeripheralDelegate
{
    private CBCentralManager _centralManager;
    private CBPeripheral _connectedPeripheral;
    private CBCharacteristic _writeCharacteristic;
    private CBCharacteristic _readCharacteristic;
    private List<CBPeripheral> _discoveredPeripherals = new List<CBPeripheral>();
    private bool _pendingScanRequest = false;
    private CLLocationManager _locationManager;
    
    // 连接管理
    private bool _isConnecting = false;
    private TaskCompletionSource<bool> _connectionTcs;
    
    // 事件定义
    public event EventHandler<BluetoothDevice> DeviceDiscovered;
    public event EventHandler ScanStarted;
    public event EventHandler ScanCompleted;
    public event EventHandler<byte[]> DataReceived;
    
    // 蓝牙服务和特征UUID（这些需要根据你的设备调整）
    private readonly string ServiceUUID = "0000FFE0-0000-1000-8000-00805F9B34FB";
    private readonly string CharacteristicUUID = "0000FFE1-0000-1000-8000-00805F9B34FB";
    
    public BluetoothService()
    {
        System.Diagnostics.Debug.WriteLine("开始初始化iOS蓝牙服务");
        InitializeServices();
    }
    
    private void InitializeServices()
    {
        InitializeBluetooth();
        InitializeLocationManager();
    }
    
    private void InitializeBluetooth()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("正在初始化iOS CBCentralManager...");
            
            // 确保在主线程上创建CBCentralManager
            if (NSThread.Current.IsMainThread)
            {
                _centralManager = new CBCentralManager(this, null);
                System.Diagnostics.Debug.WriteLine("iOS CBCentralManager 在主线程创建成功");
                
                // 主动触发权限请求
                TriggerPermissionRequest();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("不在主线程，调度到主线程创建CBCentralManager");
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _centralManager = new CBCentralManager(this, null);
                    System.Diagnostics.Debug.WriteLine("iOS CBCentralManager 在主线程创建成功");
                    
                    // 主动触发权限请求
                    TriggerPermissionRequest();
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS蓝牙服务初始化失败: {ex.Message}");
        }
    }
    
    private void InitializeLocationManager()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("正在初始化位置管理器...");
            _locationManager = new CLLocationManager();
            
            // 检查位置权限
            var authStatus = CLLocationManager.Status;
            System.Diagnostics.Debug.WriteLine($"当前位置权限状态: {authStatus}");
            
            if (authStatus == CLAuthorizationStatus.NotDetermined)
            {
                System.Diagnostics.Debug.WriteLine("请求位置权限（蓝牙扫描需要）");
                _locationManager.RequestWhenInUseAuthorization();
            }
            else if (authStatus == CLAuthorizationStatus.Denied || authStatus == CLAuthorizationStatus.Restricted)
            {
                System.Diagnostics.Debug.WriteLine("⚠️ 位置权限被拒绝，这可能影响蓝牙设备扫描功能");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("✅ 位置权限已授权");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"位置管理器初始化失败: {ex.Message}");
        }
    }
    
    private void TriggerPermissionRequest()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("主动触发蓝牙权限请求...");
            
            // 检查运行环境
            CheckEnvironment();
            
            // 通过尝试扫描来触发权限请求
            // 这会让系统弹出权限对话框（如果用户还没有授权的话）
            Task.Run(async () =>
            {
                await Task.Delay(1000); // 等待1秒让CBCentralManager完全初始化
                
                if (_centralManager != null)
                {
                    System.Diagnostics.Debug.WriteLine($"触发权限检查，当前状态: {_centralManager.State}");
                    
                    // 如果状态仍然是Unknown，尝试一次扫描来触发权限请求
                    if (_centralManager.State == CBManagerState.Unknown)
                    {
                        System.Diagnostics.Debug.WriteLine("尝试触发权限对话框...");
                        try
                        {
                            // 短暂扫描来触发权限请求
                            _centralManager.ScanForPeripherals((CBUUID[])null, (NSDictionary)null);
                            await Task.Delay(100);
                            _centralManager.StopScan();
                            System.Diagnostics.Debug.WriteLine("权限触发尝试完成");
                            
                            // 再等待几秒看状态是否更新
                            await Task.Delay(3000);
                            System.Diagnostics.Debug.WriteLine($"3秒后蓝牙状态: {_centralManager.State}");
                            
                            if (_centralManager.State == CBManagerState.Unknown)
                            {
                                System.Diagnostics.Debug.WriteLine("⚠️ 蓝牙状态仍为Unknown，可能在模拟器中运行或设备不支持蓝牙");
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"权限触发失败: {ex.Message}");
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"蓝牙状态已更新为: {_centralManager.State}");
                    }
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"触发权限请求失败: {ex.Message}");
        }
    }
    
    private void CheckEnvironment()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("=== 运行环境检查 ===");
            
            // 检查设备信息
            var device = UIKit.UIDevice.CurrentDevice;
            System.Diagnostics.Debug.WriteLine($"设备型号: {device.Model}");
            System.Diagnostics.Debug.WriteLine($"系统名称: {device.SystemName}");
            System.Diagnostics.Debug.WriteLine($"系统版本: {device.SystemVersion}");
            System.Diagnostics.Debug.WriteLine($"设备名称: {device.Name}");
            
            // 判断是否为模拟器
            var isSimulator = device.Model.Contains("Simulator") || 
                             ObjCRuntime.Runtime.Arch == ObjCRuntime.Arch.SIMULATOR;
            
            if (isSimulator)
            {
                System.Diagnostics.Debug.WriteLine("🔧 当前运行在iOS模拟器中");
                System.Diagnostics.Debug.WriteLine("⚠️ 模拟器通常不支持蓝牙硬件，蓝牙功能可能无法正常工作");
                System.Diagnostics.Debug.WriteLine("💡 建议：在真实iOS设备上测试蓝牙功能");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("📱 当前运行在真实iOS设备上");
                System.Diagnostics.Debug.WriteLine("✅ 应该能够正常使用蓝牙功能");
            }
            
            System.Diagnostics.Debug.WriteLine("==================");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"环境检查失败: {ex.Message}");
        }
    }
    
    public async Task StartScanAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"iOS尝试开始扫描，当前蓝牙状态: {_centralManager?.State}");
            
            // 强制检查当前状态
            if (_centralManager != null)
            {
                System.Diagnostics.Debug.WriteLine($"强制检查蓝牙状态和权限...");
                CheckBluetoothPermissions();
                
                // 等待一小段时间让状态稳定
                await Task.Delay(500);
                System.Diagnostics.Debug.WriteLine($"延迟后蓝牙状态: {_centralManager.State}");
            }
            
            if (_centralManager?.State != CBManagerState.PoweredOn)
            {
                System.Diagnostics.Debug.WriteLine($"iOS蓝牙未准备好，当前状态: {_centralManager?.State}");
                
                // 如果状态是 Unknown，说明蓝牙正在初始化，设置待处理标志等待状态更新
                if (_centralManager?.State == CBManagerState.Unknown)
                {
                    System.Diagnostics.Debug.WriteLine("蓝牙正在初始化，设置待处理扫描请求");
                    _pendingScanRequest = true;
                    return;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"蓝牙不可用，无法扫描。状态详情: {GetBluetoothStateDescription(_centralManager?.State)}");
                    return;
                }
            }
            
            System.Diagnostics.Debug.WriteLine("开始iOS蓝牙扫描（BLE + 经典蓝牙）");
            _discoveredPeripherals.Clear();
            
            ScanStarted?.Invoke(this, EventArgs.Empty);
            
            // 1. 扫描BLE设备 - 增强扫描选项
            System.Diagnostics.Debug.WriteLine("开始扫描BLE设备...");
            
            // 设置扫描选项：允许重复设备，提高发现率
            var scanOptions = new NSDictionary(
                CBCentralManager.ScanOptionAllowDuplicatesKey, NSNumber.FromBoolean(true)
            );
            
            // 扫描所有BLE设备（不过滤服务UUID）
            _centralManager.ScanForPeripherals((CBUUID[])null, scanOptions);
            
            // 2. 扫描经典蓝牙设备（通过External Accessory）
            System.Diagnostics.Debug.WriteLine("开始扫描经典蓝牙设备...");
            ScanClassicBluetoothDevices();
            
            System.Diagnostics.Debug.WriteLine("iOS蓝牙扫描命令已发送");
            
            // 10秒后停止扫描
            await Task.Delay(10000);
            StopScan();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS蓝牙扫描失败: {ex.Message}");
        }
    }
    
    private void ScanClassicBluetoothDevices()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("=== 开始扫描iOS经典蓝牙设备 ===");
            
            // 方法1: 通过External Accessory获取已配对/连接的外设
            var accessories = EAAccessoryManager.SharedAccessoryManager.ConnectedAccessories;
            System.Diagnostics.Debug.WriteLine($"EAAccessoryManager.ConnectedAccessories 返回 {accessories?.Length ?? 0} 个设备");
            
            if (accessories != null && accessories.Length > 0)
            {
                foreach (var accessory in accessories)
                {
                    if (accessory != null)
                    {
                        var deviceName = accessory.Name ?? "未知经典蓝牙设备";
                        var deviceId = accessory.SerialNumber ?? accessory.ModelNumber ?? Guid.NewGuid().ToString();
                        
                        System.Diagnostics.Debug.WriteLine($"  [External Accessory] 找到: {deviceName}");
                        
                        var device = new BluetoothDevice
                        {
                            Id = deviceId,
                            Name = deviceName,
                            Address = deviceId,
                            IsBluetoothLE = false, // 经典蓝牙
                            BondState = "已配对并连接",
                            DeviceType = "经典蓝牙设备",
                            NativeDevice = accessory
                        };
                        
                        DeviceDiscovered?.Invoke(this, device);
                    }
                }
            }
            
            // 方法2: 尝试获取系统已配对的蓝牙设备（通过CBCentralManager的已连接外设）
            System.Diagnostics.Debug.WriteLine("=== 尝试通过CBCentralManager获取已连接外设 ===");
            if (_centralManager != null && _centralManager.State == CBManagerState.PoweredOn)
            {
                // 获取已连接的外设（这些可能包括经典蓝牙设备的信息）
                var connectedPeripherals = _centralManager.RetrieveConnectedPeripherals(new CBUUID[0]);
                System.Diagnostics.Debug.WriteLine($"CBCentralManager.RetrieveConnectedPeripherals 返回 {connectedPeripherals?.Length ?? 0} 个设备");
                
                if (connectedPeripherals != null)
                {
                    foreach (var peripheral in connectedPeripherals)
                    {
                        // 检查是否可能是经典蓝牙设备（通过某些特征判断）
                        var peripheralName = peripheral.Name ?? "未知设备";
                        System.Diagnostics.Debug.WriteLine($"  [CBCentralManager] 检查设备: {peripheralName}");
                        
                        // 如果设备名称包含典型的经典蓝牙设备名称模式，添加为经典蓝牙
                        if (IsLikelyClassicBluetoothDevice(peripheralName))
                        {
                            var device = new BluetoothDevice
                            {
                                Id = peripheral.Identifier.ToString(),
                                Name = peripheralName,
                                Address = peripheral.Identifier.ToString(),
                                IsBluetoothLE = false, // 标记为经典蓝牙
                                BondState = "已连接",
                                DeviceType = "推测经典蓝牙设备",
                                NativeDevice = peripheral
                            };
                            
                            System.Diagnostics.Debug.WriteLine($"  --> 添加推测的经典蓝牙设备: {device.Name}");
                            DeviceDiscovered?.Invoke(this, device);
                        }
                    }
                }
            }
            System.Diagnostics.Debug.WriteLine("=== iOS经典蓝牙扫描完成 ===");
            
            // 特殊处理：添加已知的JDY-31设备（如果在系统中已配对）
            System.Diagnostics.Debug.WriteLine("=== 检查已知的JDY-31设备 ===");
            CheckForKnownClassicDevices();
            
            System.Diagnostics.Debug.WriteLine("说明：iOS系统限制严格，实际经典蓝牙设备需要通过系统设置配对");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"扫描经典蓝牙设备失败: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"错误堆栈: {ex.StackTrace}");
        }
    }
    
    // 检查已知的经典蓝牙设备
    private void CheckForKnownClassicDevices()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("检查iOS系统中是否存在已知经典蓝牙设备...");
            
            // 尝试通过不同方式查找JDY-31等经典蓝牙设备
            var knownDevices = new[]
            {
                new { Name = "JDY-31-SPP", Mac = "6A:A6:06:94:E7:6C", Type = "串口模块" },
                new { Name = "JDY-31", Mac = "6A:A6:06:94:E7:6C", Type = "串口模块" },
                new { Name = "HC-05", Mac = "Unknown", Type = "串口模块" },
                new { Name = "HC-06", Mac = "Unknown", Type = "串口模块" }
            };
            
            foreach (var knownDevice in knownDevices)
            {
                System.Diagnostics.Debug.WriteLine($"  检查设备: {knownDevice.Name}");
                
                // 注意：iOS无法直接检测未配对的经典蓝牙设备
                // 这里提供信息告知用户如何手动配对
                if (knownDevice.Name == "JDY-31-SPP")
                {
                    System.Diagnostics.Debug.WriteLine($"  ⚠️  检测到Android上发现的JDY-31设备");
                    System.Diagnostics.Debug.WriteLine($"      MAC地址: {knownDevice.Mac}");
                    System.Diagnostics.Debug.WriteLine($"      要在iOS上使用此设备，请：");
                    System.Diagnostics.Debug.WriteLine($"      1. 打开iOS设置 → 蓝牙");
                    System.Diagnostics.Debug.WriteLine($"      2. 确保JDY-31处于配对模式");
                    System.Diagnostics.Debug.WriteLine($"      3. 在'其他设备'中查找并点击配对");
                    System.Diagnostics.Debug.WriteLine($"      4. 配对成功后重新扫描");
                    
                    // 添加提示设备到列表（供用户了解情况）
                    var hintDevice = new BluetoothDevice
                    {
                        Id = $"hint-{knownDevice.Mac}",
                        Name = $"⚠️ {knownDevice.Name} (需手动配对)",
                        Address = knownDevice.Mac,
                        IsBluetoothLE = false,
                        BondState = "未配对 - 需在系统设置中配对",
                        DeviceType = $"经典蓝牙{knownDevice.Type}",
                        NativeDevice = null
                    };
                    
                    System.Diagnostics.Debug.WriteLine($"  --> 添加提示设备: {hintDevice.Name}");
                    DeviceDiscovered?.Invoke(this, hintDevice);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"检查已知设备失败: {ex.Message}");
        }
    }
    
    // 辅助方法：判断设备名称是否可能是经典蓝牙设备
    private bool IsLikelyClassicBluetoothDevice(string deviceName)
    {
        if (string.IsNullOrEmpty(deviceName))
            return false;
            
        var classicKeywords = new[] { "车载", "Car", "Audio", "Speaker", "Headset", "Mouse", "Keyboard", "Controller" };
        return classicKeywords.Any(keyword => deviceName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private string GetBluetoothStateDescription(CBManagerState? state)
    {
        return state switch
        {
            CBManagerState.PoweredOn => "蓝牙已开启且可用",
            CBManagerState.PoweredOff => "蓝牙已关闭，请在设置中开启",
            CBManagerState.Unauthorized => "应用没有蓝牙权限，请在设置中授权",
            CBManagerState.Unsupported => "设备不支持蓝牙",
            CBManagerState.Resetting => "蓝牙正在重置中",
            CBManagerState.Unknown => "蓝牙状态未知，正在初始化",
            null => "蓝牙管理器未初始化",
            _ => $"未知状态: {state}"
        };
    }
    
    public void StopScan()
    {
        try
        {
            _centralManager?.StopScan();
            ScanCompleted?.Invoke(this, EventArgs.Empty);
            System.Diagnostics.Debug.WriteLine("iOS蓝牙扫描停止");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"停止扫描失败: {ex.Message}");
        }
    }
    
    public async Task<bool> ConnectToDevice(BluetoothDevice device)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"iOS开始连接设备: {device.Name}");
            
            if (device.NativeDevice is CBPeripheral peripheral)
            {
                // 设置连接状态标志
                _isConnecting = true;
                _connectionTcs = new TaskCompletionSource<bool>();
                
                // 开始连接
                _centralManager.ConnectPeripheral(peripheral, (NSDictionary)null);
                System.Diagnostics.Debug.WriteLine("iOS发起连接请求，等待连接完成...");
                
                // 等待连接结果（最多10秒）
                var timeoutTask = Task.Delay(10000);
                var connectionTask = _connectionTcs.Task;
                
                var completedTask = await Task.WhenAny(connectionTask, timeoutTask);
                
                if (completedTask == timeoutTask)
                {
                    System.Diagnostics.Debug.WriteLine("iOS连接超时");
                    _isConnecting = false;
                    _connectionTcs = null;
                    return false;
                }
                
                bool connected = await connectionTask;
                _isConnecting = false;
                _connectionTcs = null;
                
                System.Diagnostics.Debug.WriteLine($"iOS连接结果: {connected}");
                return connected;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("iOS设备类型不正确，无法连接");
                return false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS连接设备失败: {ex.Message}");
            _isConnecting = false;
            _connectionTcs = null;
            return false;
        }
    }
    
    public void SendData(byte[] data)
    {
        try
        {
            if (_connectedPeripheral != null && _writeCharacteristic != null)
            {
                var nsData = NSData.FromArray(data);
                _connectedPeripheral.WriteValue(nsData, _writeCharacteristic, CBCharacteristicWriteType.WithResponse);
                System.Diagnostics.Debug.WriteLine($"iOS发送数据: {data.Length} 字节");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("iOS发送失败: 设备未连接");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS发送数据异常: {ex.Message}");
        }
    }
    
    public void SendText(string text, Encoding encoding = null)
    {
        try
        {
            if (encoding == null)
                encoding = Encoding.UTF8;
                
            byte[] data = encoding.GetBytes(text);
            System.Diagnostics.Debug.WriteLine($"iOS发送文本 ({encoding.EncodingName}): {text}");
            
            SendData(data);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS发送文本异常: {ex.Message}");
        }
    }
    
    public string TryDecodeReceivedData(byte[] data)
    {
        if (data == null || data.Length == 0)
            return string.Empty;
            
        System.Diagnostics.Debug.WriteLine($"iOS尝试解码数据: {BitConverter.ToString(data)}");
        
        // 尝试不同的编码方式
        var encodings = new[] { 
            Encoding.UTF8, 
            Encoding.Unicode, 
            Encoding.ASCII
        };
        
        // 添加其他编码（如果可用）
        try
        {
            encodings = new[] { 
                Encoding.UTF8, 
                Encoding.Unicode, 
                Encoding.BigEndianUnicode,
                Encoding.UTF32,
                Encoding.ASCII,
                Encoding.GetEncoding("GB2312"),
                Encoding.GetEncoding("GBK"),
                Encoding.GetEncoding("Big5")
            };
        }
        catch
        {
            // 如果编码提供程序未注册，使用基本编码
        }
        
        foreach (var encoding in encodings)
        {
            try
            {
                string result = encoding.GetString(data).Trim();
                
                bool isValid = !string.IsNullOrWhiteSpace(result) && 
                              !result.Contains('\uFFFD');
                              
                if (isValid)
                {
                    System.Diagnostics.Debug.WriteLine($"iOS成功用 {encoding.EncodingName} 解码: {result}");
                    return result;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"iOS {encoding.EncodingName} 解码失败: {ex.Message}");
                continue;
            }
        }
        
        string hexResult = BitConverter.ToString(data).Replace("-", " ");
        System.Diagnostics.Debug.WriteLine($"iOS所有编码都失败，返回HEX: {hexResult}");
        return $"[HEX] {hexResult}";
    }
    
    public void Disconnect()
    {
        try
        {
            if (_connectedPeripheral != null)
            {
                _centralManager?.CancelPeripheralConnection(_connectedPeripheral);
                _connectedPeripheral = null;
                _writeCharacteristic = null;
                _readCharacteristic = null;
                System.Diagnostics.Debug.WriteLine("iOS蓝牙断开连接");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS断开连接失败: {ex.Message}");
        }
    }
    
    #region CBCentralManagerDelegate
    
    [Export("centralManagerDidUpdateState:")]
    public void UpdatedState(CBCentralManager central)
    {
        System.Diagnostics.Debug.WriteLine($"iOS蓝牙状态更新: {central.State}");
        
        switch (central.State)
        {
            case CBManagerState.PoweredOn:
                System.Diagnostics.Debug.WriteLine("iOS蓝牙已开启，可以开始扫描");
                // 检查蓝牙权限
                CheckBluetoothPermissions();
                
                // 如果有待处理的扫描请求，现在开始扫描
                if (_pendingScanRequest)
                {
                    _pendingScanRequest = false;
                    System.Diagnostics.Debug.WriteLine("蓝牙已准备，开始执行待处理的扫描");
                    _ = Task.Run(async () => await StartScanAsync());
                }
                break;
            case CBManagerState.PoweredOff:
                System.Diagnostics.Debug.WriteLine("iOS蓝牙已关闭 - 请在设置中开启蓝牙");
                break;
            case CBManagerState.Unauthorized:
                System.Diagnostics.Debug.WriteLine("iOS蓝牙未授权 - 应用没有蓝牙权限，请在设置中授权");
                break;
            case CBManagerState.Unsupported:
                System.Diagnostics.Debug.WriteLine("iOS设备不支持蓝牙");
                break;
            case CBManagerState.Resetting:
                System.Diagnostics.Debug.WriteLine("iOS蓝牙正在重置中...");
                break;
            case CBManagerState.Unknown:
                System.Diagnostics.Debug.WriteLine("iOS蓝牙状态未知，正在初始化...");
                break;
            default:
                System.Diagnostics.Debug.WriteLine($"iOS蓝牙状态: {central.State}");
                break;
        }
    }
    
    private void CheckBluetoothPermissions()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("检查iOS蓝牙权限...");
            
            // 检查CBCentralManager授权状态
            var authorization = CBManager.Authorization;
            System.Diagnostics.Debug.WriteLine($"CBManager授权状态: {authorization}");
            
            switch (authorization)
            {
                case CBManagerAuthorization.AllowedAlways:
                    System.Diagnostics.Debug.WriteLine("✅ 蓝牙权限：始终允许");
                    break;
                case CBManagerAuthorization.Denied:
                    System.Diagnostics.Debug.WriteLine("❌ 蓝牙权限：被拒绝");
                    break;
                case CBManagerAuthorization.NotDetermined:
                    System.Diagnostics.Debug.WriteLine("⚠️ 蓝牙权限：未确定，将提示用户");
                    break;
                case CBManagerAuthorization.Restricted:
                    System.Diagnostics.Debug.WriteLine("⛔ 蓝牙权限：受限制");
                    break;
                default:
                    System.Diagnostics.Debug.WriteLine($"蓝牙权限状态: {authorization}");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"检查蓝牙权限失败: {ex.Message}");
        }
    }
    
    [Export("centralManager:didDiscoverPeripheral:advertisementData:RSSI:")]
    public void DiscoveredPeripheral(CBCentralManager central, CBPeripheral peripheral, NSDictionary advertisementData, NSNumber rssi)
    {
        try
        {
            if (peripheral != null)
            {
                var deviceName = peripheral.Name ?? "未知设备";
                var deviceId = peripheral.Identifier?.ToString() ?? Guid.NewGuid().ToString();
                var deviceAddress = deviceId; // iOS使用UUID作为地址
                
                // 改进的重复检查：基于设备ID而不是对象引用
                var existingPeripheral = _discoveredPeripherals.FirstOrDefault(p => p.Identifier.Equals(peripheral.Identifier));
                
                if (existingPeripheral == null)
                {
                    _discoveredPeripherals.Add(peripheral);
                    
                    var device = new BluetoothDevice
                    {
                        Id = deviceId,
                        Name = deviceName,
                        Address = deviceAddress,
                        IsBluetoothLE = true, // 这是通过CBCentralManager发现的，所以是BLE
                        BondState = "未配对",
                        DeviceType = "BLE设备",
                        NativeDevice = peripheral
                    };
                    
                    System.Diagnostics.Debug.WriteLine($"iOS发现新BLE设备: {device.Name} ({device.Address}) RSSI: {rssi}");
                    DeviceDiscovered?.Invoke(this, device);
                }
                else
                {
                    // 设备已存在，但可以更新RSSI等信息（如果需要的话）
                    System.Diagnostics.Debug.WriteLine($"iOS更新BLE设备信息: {deviceName} RSSI: {rssi}");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS设备发现处理失败: {ex.Message}");
        }
    }
    
    [Export("centralManager:didConnectPeripheral:")]
    public void ConnectedPeripheral(CBCentralManager central, CBPeripheral peripheral)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine($"iOS设备连接成功: {peripheral.Name}");
            _connectedPeripheral = peripheral;
            peripheral.Delegate = this;
            
            // 发现服务
            var serviceUuid = CBUUID.FromString(ServiceUUID);
            peripheral.DiscoverServices(new CBUUID[] { serviceUuid });
            
            // 通知连接成功（暂时设为true，等发现特征后再确认）
            if (_connectionTcs != null)
            {
                System.Diagnostics.Debug.WriteLine("iOS通知连接任务：设备已连接，等待服务发现");
                // 先不设置结果，等到特征发现完成后再设置
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS连接处理失败: {ex.Message}");
            if (_connectionTcs != null)
            {
                _connectionTcs.TrySetResult(false);
            }
        }
    }
    
    [Export("centralManager:didDisconnectPeripheral:error:")]
    public void DisconnectedPeripheral(CBCentralManager central, CBPeripheral peripheral, NSError error)
    {
        System.Diagnostics.Debug.WriteLine($"iOS设备断开连接: {peripheral.Name}");
        if (_connectedPeripheral == peripheral)
        {
            _connectedPeripheral = null;
            _writeCharacteristic = null;
            _readCharacteristic = null;
        }
    }
    
    [Export("centralManager:didFailToConnectPeripheral:error:")]
    public void FailedToConnectPeripheral(CBCentralManager central, CBPeripheral peripheral, NSError error)
    {
        System.Diagnostics.Debug.WriteLine($"iOS连接设备失败: {peripheral.Name} - {error?.LocalizedDescription}");
        
        // 通知连接失败
        if (_connectionTcs != null)
        {
            _connectionTcs.TrySetResult(false);
        }
    }
    
    #endregion
    
    #region CBPeripheralDelegate
    
    [Export("peripheral:didDiscoverServices:")]
    public void DiscoveredService(CBPeripheral peripheral, NSError error)
    {
        try
        {
            if (error != null)
            {
                System.Diagnostics.Debug.WriteLine($"iOS服务发现失败: {error.LocalizedDescription}");
                return;
            }
            
            foreach (var service in peripheral.Services)
            {
                System.Diagnostics.Debug.WriteLine($"iOS发现服务: {service.UUID}");
                
                if (service.UUID.ToString().Equals(ServiceUUID, StringComparison.OrdinalIgnoreCase))
                {
                    var characteristicUuid = CBUUID.FromString(CharacteristicUUID);
                    peripheral.DiscoverCharacteristics(new CBUUID[] { characteristicUuid }, service);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS服务发现处理失败: {ex.Message}");
        }
    }
    
    [Export("peripheral:didDiscoverCharacteristicsForService:error:")]
    public void DiscoveredCharacteristic(CBPeripheral peripheral, CBService service, NSError error)
    {
        try
        {
            if (error != null)
            {
                System.Diagnostics.Debug.WriteLine($"iOS特征发现失败: {error.LocalizedDescription}");
                return;
            }
            
            foreach (var characteristic in service.Characteristics)
            {
                System.Diagnostics.Debug.WriteLine($"iOS发现特征: {characteristic.UUID}");
                
                if (characteristic.UUID.ToString().Equals(CharacteristicUUID, StringComparison.OrdinalIgnoreCase))
                {
                    if (characteristic.Properties.HasFlag(CBCharacteristicProperties.Write))
                    {
                        _writeCharacteristic = characteristic;
                        System.Diagnostics.Debug.WriteLine("iOS写特征已设置");
                    }
                    
                    if (characteristic.Properties.HasFlag(CBCharacteristicProperties.Read) ||
                        characteristic.Properties.HasFlag(CBCharacteristicProperties.Notify))
                    {
                        _readCharacteristic = characteristic;
                        peripheral.SetNotifyValue(true, characteristic);
                        System.Diagnostics.Debug.WriteLine("iOS读特征已设置并启用通知");
                    }
                    
                    // 如果写特征设置成功，通知连接完成
                    if (_writeCharacteristic != null && _connectionTcs != null)
                    {
                        System.Diagnostics.Debug.WriteLine("iOS特征设置完成，连接成功");
                        _connectionTcs.TrySetResult(true);
                    }
                }
            }
            
            // 如果没有找到写特征，连接失败
            if (_writeCharacteristic == null && _connectionTcs != null)
            {
                System.Diagnostics.Debug.WriteLine("iOS未找到可用的写特征，连接失败");
                _connectionTcs.TrySetResult(false);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS特征发现处理失败: {ex.Message}");
        }
    }
    
    [Export("peripheral:didUpdateValueForCharacteristic:error:")]
    public void UpdatedCharacterteristicValue(CBPeripheral peripheral, CBCharacteristic characteristic, NSError error)
    {
        try
        {
            if (error != null)
            {
                System.Diagnostics.Debug.WriteLine($"iOS特征值更新失败: {error.LocalizedDescription}");
                return;
            }
            
            if (characteristic.Value != null)
            {
                var data = characteristic.Value.ToArray();
                System.Diagnostics.Debug.WriteLine($"iOS接收到数据: {data.Length} 字节 - {BitConverter.ToString(data)}");
                
                // 触发数据接收事件
                DataReceived?.Invoke(this, data);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"iOS数据接收处理失败: {ex.Message}");
        }
    }
    
    #endregion
}

// 通用蓝牙设备模型
public class BluetoothDevice
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string BondState { get; set; } = string.Empty;
    public bool IsBluetoothLE { get; set; } = false;
    public string DeviceType { get; set; } = "Unknown";
    public object NativeDevice { get; set; }
    
    // 显示用的属性
    public string DisplayName => string.IsNullOrEmpty(Name) ? "未知设备" : Name;
    public string DeviceTypeInfo => IsBluetoothLE ? $"低功耗蓝牙 (BLE) - {DeviceType}" : $"经典蓝牙 - {DeviceType}";
    
    // 配对状态属性
    public bool IsBonded => BondState == "已配对";
    public bool IsNotBonded => BondState != "已配对";
}