namespace ChainwayR3SDemo.Services;

public enum ConnectionType
{
    None,
    Usb,
    SerialCom,
    TcpIp,
    Simulation
}

public class R3SReaderService : IDisposable
{
    private CancellationTokenSource? _scanCts;
    private Task? _scanTask;
    private readonly Random _rng = new();

    public ConnectionType ActiveConnection { get; private set; } = ConnectionType.None;
    public bool IsConnected => ActiveConnection != ConnectionType.None;
    public bool IsSimulationMode => ActiveConnection == ConnectionType.Simulation;
    public bool IsScanning { get; private set; }
    public byte CurrentPowerDbm { get; private set; } = 20;

    public event Action<RawTagRead>? TagRead;
    public event Action<string>? StatusChanged;

    public bool ConnectUsb()
    {
        Disconnect();
        try
        {
            if (NativeUhfApi.OpenUsb())
            {
                ActiveConnection = ConnectionType.Usb;
                NativeUhfApi.SetPower(CurrentPowerDbm);
                StatusChanged?.Invoke($"USB Connected (R3S) • {CurrentPowerDbm} dBm");
                return true;
            }
            StatusChanged?.Invoke("ไม่พบเครื่องอ่าน R3S บน USB");
            return false;
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"เชื่อมต่อ USB ไม่สำเร็จ: {ex.Message}");
            return false;
        }
    }

    public bool ConnectCom(int comNumber, int baud = 115200)
    {
        Disconnect();
        try
        {
            if (NativeUhfApi.OpenCom(comNumber, baud))
            {
                ActiveConnection = ConnectionType.SerialCom;
                NativeUhfApi.SetPower(CurrentPowerDbm);
                StatusChanged?.Invoke($"COM{comNumber} Connected ({baud} bps) • {CurrentPowerDbm} dBm");
                return true;
            }
            StatusChanged?.Invoke($"ไม่สามารถเปิดพอร์ต COM{comNumber} ได้");
            return false;
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"เชื่อมต่อ COM{comNumber} ไม่สำเร็จ: {ex.Message}");
            return false;
        }
    }

    public bool ConnectTcp(string ip, uint port)
    {
        Disconnect();
        try
        {
            if (NativeUhfApi.ConnectTcp(ip, port))
            {
                ActiveConnection = ConnectionType.TcpIp;
                NativeUhfApi.SetPower(CurrentPowerDbm);
                StatusChanged?.Invoke($"TCP/IP Connected ({ip}:{port}) • {CurrentPowerDbm} dBm");
                return true;
            }
            StatusChanged?.Invoke($"ไม่สามารถเชื่อมต่อ {ip}:{port} ได้");
            return false;
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"เชื่อมต่อ TCP/IP ไม่สำเร็จ: {ex.Message}");
            return false;
        }
    }

    public void EnableSimulation()
    {
        Disconnect();
        ActiveConnection = ConnectionType.Simulation;
        StatusChanged?.Invoke("Simulation Mode (Demo Offline) • พร้อมใช้งาน");
    }

    public void Disconnect()
    {
        StopScan();
        switch (ActiveConnection)
        {
            case ConnectionType.Usb:
                NativeUhfApi.CloseUsb();
                break;
            case ConnectionType.SerialCom:
                NativeUhfApi.CloseCom();
                break;
            case ConnectionType.TcpIp:
                NativeUhfApi.DisconnectTcp();
                break;
        }
        ActiveConnection = ConnectionType.None;
        StatusChanged?.Invoke("ไม่ได้เชื่อมต่อเครื่องอ่าน");
    }

    public bool SetPower(byte powerDbm)
    {
        CurrentPowerDbm = powerDbm;
        if (!IsConnected) return true;
        if (IsSimulationMode)
        {
            StatusChanged?.Invoke($"Simulation Mode • {powerDbm} dBm");
            return true;
        }
        bool ok = NativeUhfApi.SetPower(powerDbm);
        if (ok)
        {
            StatusChanged?.Invoke($"{ActiveConnection} Connected • {powerDbm} dBm");
        }
        return ok;
    }

    public bool StartScan(Func<IReadOnlyList<string>>? simulationEpcProvider = null)
    {
        if (!IsConnected) return false;
        if (IsScanning) return true;

        if (!IsSimulationMode && !NativeUhfApi.StartInventory())
        {
            StatusChanged?.Invoke("ไม่สามารถเริ่มสแกนได้");
            return false;
        }

        IsScanning = true;
        _scanCts = new CancellationTokenSource();
        var token = _scanCts.Token;

        _scanTask = IsSimulationMode
            ? Task.Run(() => SimulationLoopAsync(simulationEpcProvider, token), token)
            : Task.Run(() => HardwarePollLoopAsync(token), token);

        return true;
    }

    public void StopScan()
    {
        if (!IsScanning) return;
        IsScanning = false;
        _scanCts?.Cancel();
        try { _scanTask?.Wait(400); } catch { }
        _scanCts?.Dispose();
        _scanCts = null;
        _scanTask = null;

        if (IsConnected && !IsSimulationMode)
        {
            try { NativeUhfApi.StopInventory(); } catch { }
        }
    }

    private async Task HardwarePollLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var tag = NativeUhfApi.GetTagData();
                if (tag != null)
                    TagRead?.Invoke(tag);
                else
                    await Task.Delay(15, token);
            }
            catch (OperationCanceledException) { break; }
            catch { await Task.Delay(50, token); }
        }
    }

    private async Task SimulationLoopAsync(Func<IReadOnlyList<string>>? epcProvider, CancellationToken token)
    {
        var fallbackEpcs = new List<string>
        {
            "E2806894000040206C830001",
            "E2806894000040206C830002",
            "E2806894000040206C830003",
            "ABCD5605"
        };

        int step = 0;
        while (!token.IsCancellationRequested)
        {
            try
            {
                var pool = epcProvider?.Invoke().Where(e => !string.IsNullOrWhiteSpace(e)).ToList()
                           ?? new List<string>();
                if (pool.Count == 0) pool = fallbackEpcs;

                string epc = (step % 6 == 5)
                    ? "FF00DEMO9988776655443322"
                    : pool[step % pool.Count];

                double rssi = Math.Round(-38.0 - _rng.NextDouble() * 24.0, 1);
                string tid = "E2806894200040206C83" + (step % 90 + 10).ToString("X2") + "55";
                TagRead?.Invoke(new RawTagRead(epc, tid, rssi, 1));

                step++;
                await Task.Delay(750, token);
            }
            catch (OperationCanceledException) { break; }
        }
    }

    public async Task<RawTagRead?> ScanSingleTagAsync(int timeoutMs = 3500)
    {
        if (!IsConnected) return null;
        if (IsScanning) StopScan();

        if (IsSimulationMode)
        {
            await Task.Delay(300);
            string mockEpc = $"E280689400004020{_rng.Next(0x1000, 0xFFFF):X4}{_rng.Next(0x1000, 0xFFFF):X4}";
            string mockTid = $"E2806894200040206C83{_rng.Next(0x10, 0xFF):X2}55";
            return new RawTagRead(mockEpc, mockTid, -44.5, 1);
        }

        RawTagRead? found = null;
        try
        {
            if (!NativeUhfApi.StartInventory()) return null;

            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                var tag = NativeUhfApi.GetTagData();
                if (tag != null && !string.IsNullOrWhiteSpace(tag.Epc))
                {
                    found = tag;
                    break;
                }
                await Task.Delay(25);
            }
        }
        finally
        {
            try { NativeUhfApi.StopInventory(); } catch { }
        }

        if (found != null && string.IsNullOrWhiteSpace(found.Tid))
        {
            string? tid = NativeUhfApi.ReadTid();
            if (!string.IsNullOrWhiteSpace(tid))
                found = found with { Tid = tid };
        }

        return found;
    }

    public Task<(bool Success, string Message)> WriteEpcSafeAsync(
        string? tidFilterHex, string newEpcHex, bool autoAdjustPc, string accessPwdHex = "00000000")
    {
        return Task.Run(() =>
        {
            if (!IsConnected) return (false, "กรุณาเชื่อมต่อเครื่องอ่านก่อน");

            string cleanEpc = newEpcHex.Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
            if (cleanEpc.Length == 0 || cleanEpc.Length % 4 != 0 || NativeUhfApi.HexToBytes(cleanEpc).Length == 0)
                return (false, "รหัส EPC ต้องเป็นเลขฐานสิบหก (0-9, A-F) และหาร 4 ลงตัว");

            if (IsSimulationMode)
            {
                Thread.Sleep(250);
                return (true, $"[Simulation] เขียน EPC ใหม่ ({cleanEpc}) สำเร็จ");
            }

            if (IsScanning) StopScan();

            bool ok = NativeUhfApi.WriteEpc(tidFilterHex, cleanEpc, autoAdjustPc, accessPwdHex);
            return ok
                ? (true, $"เขียน EPC ใหม่ ({cleanEpc}) สำเร็จ")
                : (false, "เขียนไม่สำเร็จ — ตรวจสอบระยะวาง Tag หรือ Access Password");
        });
    }

    public void Dispose() => Disconnect();
}
