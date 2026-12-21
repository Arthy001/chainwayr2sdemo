using System.Runtime.InteropServices;

namespace ChainwayR3SDemo.Services;

public record RawTagRead(string Epc, string Tid, double Rssi, int Antenna);

public static class NativeUhfApi
{
    private const byte CellConnectId = 1;
    private const byte CellUhfPc = 3;
    private const byte CellUhfRssi = 4;
    private const byte CellUhfAntenna = 5;
    private const byte CellUhfEpc = 6;
    private const byte CellUhfTid = 7;

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UsbOpen();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern void UsbClose();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFOpen(int comName);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFOpenWithBaud(int comName, int baud);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFClose();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern int UHFConnect(string ip, uint port);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFDisconnect();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetPower(byte save, byte uPower);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetPower(ref byte uPower);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetRegion(byte saveflag, byte region);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetRegion(ref byte region);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetRFLink(byte saveflag, byte mode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetRFLink(ref byte uMode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetFastID(byte flag);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetFastID(ref byte flag);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetTagfocus(byte flag);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetTagfocus(ref byte flag);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetEPCTIDMode(byte saveflag, byte mode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetDefaultMode();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetTemperature(ref int temperature);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFInventory();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFStopGet();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetTagData(byte[] tdata, int recvlen);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHF_GetReceived_EX(ref int uLenUii, byte[] uUii);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFReadData(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData,
        byte uBank, int uPtr, int uCnt, byte[] uReadDatabuf, ref int uReadDataLen);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFWriteData(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData,
        byte uBank, int uPtr, byte uCnt, byte[] uDatabuf);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFBlockWriteData(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData,
        byte uBank, int uPtr, int uCnt, byte[] uDatabuf);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFBlockEraseData(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData,
        byte uBank, int uPtr, byte uCnt);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFLockTag(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData, byte[] lockbuf);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFKillTag(
        byte[] uAccessPwd, byte filterBank, int filterStartAddr, int filterLen, byte[] filterData);

    // Version, Beep, WorkMode
    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetHardwareVersion(byte[] version);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetSoftwareVersion(byte[] version);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetBeep(byte mode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetBeep(byte[] mode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFSetWorkMode(byte mode);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int UHFGetWorkMode(byte[] mode);

    // HF 14443A & 15693
    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFGetVer(byte[] pcVer, byte[] pcVerLen);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFTurnOnRF();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFTurnOffRF();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFActivateTypeA(int cMode, byte[] pcATQA);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFHaltTypeA();

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFAuthentication(byte cMode, byte cBlock, byte[] pcKey);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFReadBlock(byte cBlock, byte[] pcBlockData);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HFWriteBlock(byte cBlock, byte[] pcBlockData);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HF15693Inventory(byte cMode, byte afi, byte[] pcData, byte[] dataLen);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HF15693Read(byte cMode, byte[] pcUid, int cUidLen, int iStartBlock, int cBlockNum, byte[] pData, byte[] pDataLen);

    [DllImport("UHFAPI.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int HF15693Write(byte cMode, byte[] pcUid, int cUidLen, int iStartBlock, int cBlockNum, byte[] pwData, byte wLen);

    // Connection
    public static bool OpenUsb() => UsbOpen() == 0;
    public static void CloseUsb() { try { UsbClose(); } catch { } }

    public static bool OpenCom(int comNumber, int baud = 115200)
        => baud == 115200 ? UHFOpen(comNumber) == 0 : UHFOpenWithBaud(comNumber, baud) == 0;
    public static void CloseCom() { try { UHFClose(); } catch { } }

    public static bool ConnectTcp(string ip, uint port) => UHFConnect(ip, port) == 0;
    public static void DisconnectTcp() { try { UHFDisconnect(); } catch { } }

    // Power & Config
    public static bool SetPower(byte powerDbm, bool save = false)
        => UHFSetPower(save ? (byte)1 : (byte)0, Math.Clamp(powerDbm, (byte)5, (byte)30)) == 0;

    public static bool GetPower(out byte powerDbm)
    {
        byte p = 0;
        bool ok = UHFGetPower(ref p) == 0;
        powerDbm = p;
        return ok;
    }

    public static bool SetRegion(byte region, bool save = true) => UHFSetRegion(save ? (byte)1 : (byte)0, region) == 0;
    public static bool GetRegion(out byte region) { byte r = 0; bool ok = UHFGetRegion(ref r) == 0; region = r; return ok; }

    public static bool SetRFLink(byte mode, bool save = true) => UHFSetRFLink(save ? (byte)1 : (byte)0, mode) == 0;
    public static bool GetRFLink(out byte mode) { byte m = 0; bool ok = UHFGetRFLink(ref m) == 0; mode = m; return ok; }

    public static bool SetFastId(bool enable) => UHFSetFastID(enable ? (byte)1 : (byte)0) == 0;
    public static bool GetFastId(out bool enabled) { byte f = 0; bool ok = UHFGetFastID(ref f) == 0; enabled = f == 1; return ok; }

    public static bool SetTagFocus(bool enable) => UHFSetTagfocus(enable ? (byte)1 : (byte)0) == 0;
    public static bool GetTagFocus(out bool enabled) { byte f = 0; bool ok = UHFGetTagfocus(ref f) == 0; enabled = f == 1; return ok; }

    public static bool SetEpcTidMode(bool enableTid) => UHFSetEPCTIDMode(0, enableTid ? (byte)1 : (byte)0) == 0;
    public static bool ResetFactoryDefault() => UHFSetDefaultMode() == 0;

    public static bool GetModuleTemperature(out int tempC)
    {
        int t = 0;
        bool ok = UHFGetTemperature(ref t) == 0;
        tempC = t;
        return ok;
    }

    // Inventory
    public static bool StartInventory() => UHFInventory() == 0;
    public static bool StopInventory() => UHFStopGet() == 0;

    public static RawTagRead? GetTagData()
    {
        byte[] buffer = new byte[256];
        int len = UHFGetTagData(buffer, buffer.Length);
        if (len > 0)
        {
            string epc = string.Empty;
            string tid = string.Empty;
            double rssi = -60.0;
            int ant = 1;

            int index = 0;
            while (index + 2 <= len)
            {
                byte type = buffer[index++];
                byte cellLen = buffer[index++];
                if (index + cellLen > len) break;

                var span = buffer.AsSpan(index, cellLen);
                index += cellLen;

                switch (type)
                {
                    case CellUhfEpc:
                        epc = Convert.ToHexString(span);
                        break;
                    case CellUhfTid:
                        int tidBytes = Math.Min(12, span.Length);
                        tid = Convert.ToHexString(span[..tidBytes]);
                        break;
                    case CellUhfRssi when span.Length >= 2:
                        int rssiRaw = ((span[0] << 8) | span[1]) - 65535;
                        rssi = Math.Round(rssiRaw / 10.0, 1);
                        break;
                    case CellUhfAntenna when span.Length >= 1:
                        ant = span[0];
                        break;
                    case CellConnectId:
                    case CellUhfPc:
                        break;
                }
            }

            if (!string.IsNullOrEmpty(epc))
                return new RawTagRead(epc, tid, rssi, ant);
        }

        // Fallback for R1 / older UHF readers using UHF_GetReceived_EX
        int uLen = 0;
        byte[] bufEx = new byte[256];
        if (UHF_GetReceived_EX(ref uLen, bufEx) == 0 && uLen > 3)
        {
            int uiiLen = bufEx[0];
            if (uiiLen > 2 && 1 + uiiLen <= uLen)
            {
                string epc = Convert.ToHexString(bufEx, 3, uiiLen - 2);
                string tid = string.Empty;
                double rssi = -60.0;
                int ant = 1;

                int tidLenIdx = 1 + uiiLen;
                if (tidLenIdx < uLen)
                {
                    int tidLen = bufEx[tidLenIdx];
                    int tidStart = tidLenIdx + 1;
                    if (tidLen > 0 && tidStart + tidLen <= uLen)
                    {
                        tid = Convert.ToHexString(bufEx, tidStart, Math.Min(12, tidLen));
                    }
                    int rssiIdx = tidStart + tidLen;
                    if (rssiIdx + 2 <= uLen)
                    {
                        int rssiRaw = ((bufEx[rssiIdx] << 8) | bufEx[rssiIdx + 1]) - 65535;
                        rssi = Math.Round(rssiRaw / 10.0, 1);
                    }
                    int antIdx = rssiIdx + 2;
                    if (antIdx < uLen)
                    {
                        ant = bufEx[antIdx];
                    }
                }
                return new RawTagRead(epc, tid, rssi, ant);
            }
        }

        return null;
    }

    // Read / Write / Block / Lock / Kill
    public static string? ReadData(byte bank, int ptr, int words, string accessPwdHex = "00000000",
        byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4) pwd = new byte[4];
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();
        byte[] readBuf = new byte[512];
        int readLen = 0;

        int res = UHFReadData(pwd, filterBank, filterPtr, filterLen, filterData, bank, ptr, words, readBuf, ref readLen);
        return (res == 0 && readLen > 0) ? Convert.ToHexString(readBuf, 0, readLen) : null;
    }

    public static string? ReadTid(string accessPwdHex = "00000000", int words = 6)
        => ReadData(2, 0, words, accessPwdHex);

    public static bool WriteData(byte bank, int ptr, int words, string hexData, string accessPwdHex = "00000000",
        byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4) pwd = new byte[4];
        byte[] data = HexToBytes(hexData);
        if (data.Length == 0 || data.Length % 2 != 0) return false;
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();

        return UHFWriteData(pwd, filterBank, filterPtr, filterLen, filterData, bank, ptr, (byte)words, data) == 0;
    }

    public static bool BlockWriteData(byte bank, int ptr, int words, string hexData, string accessPwdHex = "00000000",
        byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4) pwd = new byte[4];
        byte[] data = HexToBytes(hexData);
        if (data.Length == 0 || data.Length % 2 != 0) return false;
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();

        return UHFBlockWriteData(pwd, filterBank, filterPtr, filterLen, filterData, bank, ptr, words, data) == 0;
    }

    public static bool BlockEraseData(byte bank, int ptr, int words, string accessPwdHex = "00000000",
        byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4) pwd = new byte[4];
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();

        return UHFBlockEraseData(pwd, filterBank, filterPtr, filterLen, filterData, bank, ptr, (byte)words) == 0;
    }

    public static bool WriteEpc(string? tidFilterHex, string newEpcHex, bool autoAdjustPc, string accessPwdHex = "00000000")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4) pwd = new byte[4];

        byte[] epcBytes = HexToBytes(newEpcHex);
        if (epcBytes.Length == 0 || epcBytes.Length % 2 != 0) return false;

        byte filterBank = 1;
        int filterPtr = 32;
        int filterLen = 0;
        byte[] filterData = Array.Empty<byte>();

        if (!string.IsNullOrWhiteSpace(tidFilterHex))
        {
            byte[] tidBytes = HexToBytes(tidFilterHex);
            if (tidBytes.Length > 0)
            {
                filterBank = 2;
                filterPtr = 0;
                filterLen = tidBytes.Length * 8;
                filterData = tidBytes;
            }
        }

        if (autoAdjustPc)
        {
            byte[] payload = new byte[epcBytes.Length + 2];
            payload[0] = (byte)((epcBytes.Length / 2) << 3);
            payload[1] = 0x00;
            Array.Copy(epcBytes, 0, payload, 2, epcBytes.Length);
            byte wordCount = (byte)(payload.Length / 2);
            return UHFWriteData(pwd, filterBank, filterPtr, filterLen, filterData, 1, 1, wordCount, payload) == 0;
        }
        else
        {
            byte wordCount = (byte)(epcBytes.Length / 2);
            return UHFWriteData(pwd, filterBank, filterPtr, filterLen, filterData, 1, 2, wordCount, epcBytes) == 0;
        }
    }

    public static bool LockTag(string accessPwdHex, byte[] lockBuf, byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(accessPwdHex);
        if (pwd.Length != 4 || lockBuf.Length != 3) return false;
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();
        return UHFLockTag(pwd, filterBank, filterPtr, filterLen, filterData, lockBuf) == 0;
    }

    public static bool KillTag(string killPwdHex, byte filterBank = 1, int filterPtr = 32, int filterLen = 0, string filterHex = "")
    {
        byte[] pwd = HexToBytes(killPwdHex);
        if (pwd.Length != 4) return false;
        byte[] filterData = filterLen > 0 ? HexToBytes(filterHex) : Array.Empty<byte>();
        return UHFKillTag(pwd, filterBank, filterPtr, filterLen, filterData) == 0;
    }

    public static byte[] HexToBytes(string hex)
    {
        string clean = hex.Replace(" ", "").Replace("-", "").Trim();
        if (clean.Length == 0 || clean.Length % 2 != 0) return Array.Empty<byte>();
        try { return Convert.FromHexString(clean); }
        catch { return Array.Empty<byte>(); }
    }

    // Version, Beep, WorkMode
    public static string GetHardwareVersion()
    {
        byte[] buf = new byte[64];
        return UHFGetHardwareVersion(buf) == 0 ? System.Text.Encoding.ASCII.GetString(buf).TrimEnd('\0') : "N/A";
    }

    public static string GetSoftwareVersion()
    {
        byte[] buf = new byte[64];
        return UHFGetSoftwareVersion(buf) == 0 ? System.Text.Encoding.ASCII.GetString(buf).TrimEnd('\0') : "N/A";
    }

    public static bool SetBeep(bool enable) => UHFSetBeep(enable ? (byte)1 : (byte)0) == 0;
    public static bool GetBeep(out bool enabled) { byte[] b = new byte[4]; bool ok = UHFGetBeep(b) == 0; enabled = b[0] == 1; return ok; }

    public static bool SetWorkMode(byte mode) => UHFSetWorkMode(mode) == 0;
    public static bool GetWorkMode(out byte mode) { byte[] m = new byte[4]; bool ok = UHFGetWorkMode(m) == 0; mode = m[0]; return ok; }

    // HF Helpers
    public static bool HfTurnOn() => HFTurnOnRF() == 0;
    public static bool HfTurnOff() => HFTurnOffRF() == 0;

    public static string? HfGetVersion()
    {
        byte[] ver = new byte[64];
        byte[] len = new byte[4];
        if (HFGetVer(ver, len) == 0 && len[0] > 0)
            return System.Text.Encoding.ASCII.GetString(ver, 0, len[0]);
        return null;
    }

    public static string? HfActivate14443A()
    {
        byte[] atqa = new byte[32];
        if (HFActivateTypeA(0x52, atqa) == 0)
        {
            int uidLen = atqa[2];
            if (uidLen > 0 && 3 + uidLen <= atqa.Length)
                return Convert.ToHexString(atqa, 3, uidLen);
        }
        return null;
    }

    public static bool HfAuth14443A(byte block, string keyHex = "FFFFFFFFFFFF", bool keyA = true)
    {
        byte[] key = HexToBytes(keyHex);
        if (key.Length != 6) return false;
        return HFAuthentication(keyA ? (byte)0x60 : (byte)0x61, block, key) == 0;
    }

    public static string? HfReadBlock14443A(byte block)
    {
        byte[] data = new byte[16];
        return HFReadBlock(block, data) == 0 ? Convert.ToHexString(data) : null;
    }

    public static bool HfWriteBlock14443A(byte block, string hex16Bytes)
    {
        byte[] data = HexToBytes(hex16Bytes);
        if (data.Length != 16) return false;
        return HFWriteBlock(block, data) == 0;
    }

    public static string? HfInventory15693()
    {
        byte[] data = new byte[64];
        byte[] len = new byte[4];
        if (HF15693Inventory(0, 0, data, len) == 0 && len[0] >= 10)
        {
            // UID is 8 bytes starting at offset 2
            return Convert.ToHexString(data, 2, 8);
        }
        return null;
    }

    public static string? HfRead15693(string uidHex, int block, int count = 1)
    {
        byte[] uid = HexToBytes(uidHex);
        if (uid.Length != 8) return null;
        byte[] buf = new byte[128];
        byte[] len = new byte[4];
        if (HF15693Read(0, uid, uid.Length, block, count, buf, len) == 0 && len[0] > 0)
            return Convert.ToHexString(buf, 0, len[0]);
        return null;
    }

    public static bool HfWrite15693(string uidHex, int block, string hexData)
    {
        byte[] uid = HexToBytes(uidHex);
        byte[] data = HexToBytes(hexData);
        if (uid.Length != 8 || data.Length == 0) return false;
        return HF15693Write(0, uid, uid.Length, block, 1, data, (byte)data.Length) == 0;
    }
}
