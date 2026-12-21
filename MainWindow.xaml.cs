using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChainwayR3SDemo.Models;
using ChainwayR3SDemo.Services;
using Microsoft.Win32;

namespace ChainwayR3SDemo;

public partial class MainWindow : Window
{
    private readonly ProductRepository _repo = new();
    private readonly R3SReaderService _reader = new();

    private readonly ObservableCollection<ProductItem> _products = new();
    private readonly ObservableCollection<ScannedTagItem> _scannedTags = new();
    private readonly ObservableCollection<AuditItem> _auditItems = new();

    private readonly Dictionary<string, ScannedTagItem> _scannedMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AuditItem> _auditMap = new(StringComparer.OrdinalIgnoreCase);

    private ICollectionView? _liveView;
    private ICollectionView? _auditView;
    private ICollectionView? _catalogView;

    private ProductItem? _editingProduct;
    private string _editingImageFileName = string.Empty;
    private bool _isAuditScanning;

    public MainWindow()
    {
        InitializeComponent();

        _reader.TagRead += OnTagReadFromReader;
        _reader.StatusChanged += OnReaderStatusChanged;

        LoadCatalog();
        SetupViews();
        UpdateLiveKpis();
        UpdateAuditSummary();
        ResetEditorForNew();
    }

    private void LoadCatalog()
    {
        _products.Clear();
        foreach (var item in _repo.LoadProducts())
            _products.Add(item);
        RebuildAuditList();
    }

    private void SetupViews()
    {
        _liveView = CollectionViewSource.GetDefaultView(_scannedTags);
        _liveView.Filter = FilterLiveItem;
        LiveCardList.ItemsSource = _liveView;
        SpotlightListBox.ItemsSource = _liveView;
        LiveDataGrid.ItemsSource = _liveView;

        _auditView = CollectionViewSource.GetDefaultView(_auditItems);
        _auditView.Filter = FilterAuditItem;
        AuditCardList.ItemsSource = _auditView;
        AuditDataGrid.ItemsSource = _auditView;

        _catalogView = CollectionViewSource.GetDefaultView(_products);
        _catalogView.Filter = FilterCatalogItem;
        CatalogListBox.ItemsSource = _catalogView;
    }

    private void RebuildAuditList()
    {
        _auditItems.Clear();
        _auditMap.Clear();
        foreach (var product in _products.Where(p => p.HasBoundTag))
        {
            var audit = new AuditItem(product);
            _auditItems.Add(audit);
            _auditMap[product.Epc] = audit;
        }
        UpdateAuditSummary();
    }

    // ==================== NAVIGATION ====================
    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;

        PanelLiveScan.Visibility = NavLiveScan.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelAudit.Visibility = NavAudit.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelCatalog.Visibility = NavCatalog.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelWriter.Visibility = NavWriter.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        PanelItReadWrite.Visibility = NavItReadWrite.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelItConfig.Visibility = NavItConfig.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelItKillLock.Visibility = NavItKillLock.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelItInfoTemp.Visibility = NavItInfoTemp.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelItSpecial.Visibility = NavItSpecial.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BtnOpenDataFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = _repo.DataDirectory, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"เปิดโฟลเดอร์ไม่สำเร็จ: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ==================== CONNECTION & POWER ====================
    private void CmbConnMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        int idx = CmbConnMode.SelectedIndex;
        if (idx == 0) // USB
        {
            TxtConnParam1.Visibility = Visibility.Collapsed;
            TxtConnParam2.Visibility = Visibility.Collapsed;
        }
        else if (idx == 1) // COM
        {
            TxtConnParam1.Visibility = Visibility.Visible;
            TxtConnParam2.Visibility = Visibility.Visible;
            TxtConnParam1.Text = "3";
            TxtConnParam2.Text = "115200";
        }
        else // TCP/IP
        {
            TxtConnParam1.Visibility = Visibility.Visible;
            TxtConnParam2.Visibility = Visibility.Visible;
            TxtConnParam1.Text = "192.168.99.202";
            TxtConnParam2.Text = "8888";
        }
    }

    private void OnReaderStatusChanged(string message)
    {
        Dispatcher.Invoke(() =>
        {
            TxtConnectionStatus.Text = message;
            if (_reader.IsConnected)
            {
                StatusDot.Fill = _reader.IsSimulationMode
                    ? new SolidColorBrush(Color.FromRgb(180, 83, 9))
                    : new SolidColorBrush(Color.FromRgb(15, 118, 110));
                BtnConnect.Content = _reader.IsSimulationMode ? "เชื่อมต่อ" : "ตัดการเชื่อมต่อ";
            }
            else
            {
                StatusDot.Fill = new SolidColorBrush(Color.FromRgb(161, 161, 170));
                BtnConnect.Content = "เชื่อมต่อ";
            }
            SyncScanButtons();
        });
    }

    private void BtnConnect_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsConnected && !_reader.IsSimulationMode)
        {
            _reader.Disconnect();
            _isAuditScanning = false;
            SyncScanButtons();
            return;
        }

        int idx = CmbConnMode.SelectedIndex;
        if (idx == 0)
        {
            _reader.ConnectUsb();
        }
        else if (idx == 1)
        {
            if (int.TryParse(TxtConnParam1.Text.Trim(), out int com) &&
                int.TryParse(TxtConnParam2.Text.Trim(), out int baud))
            {
                _reader.ConnectCom(com, baud);
            }
            else
            {
                MessageBox.Show("กรุณาระบุหมายเลข COM Port และ Baudrate เป็นตัวเลข", "Invalid COM", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        else
        {
            if (uint.TryParse(TxtConnParam2.Text.Trim(), out uint port))
            {
                _reader.ConnectTcp(TxtConnParam1.Text.Trim(), port);
            }
            else
            {
                MessageBox.Show("กรุณาระบุ IP และ Port ให้ถูกต้อง", "Invalid TCP/IP", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void BtnSimulate_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode)
        {
            _reader.Disconnect();
            _isAuditScanning = false;
            SyncScanButtons();
            return;
        }
        _reader.EnableSimulation();
    }

    private void PowerPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && byte.TryParse(rb.Tag?.ToString(), out byte dbm))
            _reader.SetPower(dbm);
    }

    private void SyncScanButtons()
    {
        bool scanning = _reader.IsScanning;
        BtnLiveStartStop.Content = (scanning && !_isAuditScanning) ? "หยุดสแกน" : "เริ่มสแกน";
        BtnAuditStartStop.Content = (scanning && _isAuditScanning) ? "หยุดตรวจนับ" : "เริ่มตรวจนับ";
    }

    // ==================== TAG READ DISPATCH ====================
    private void OnTagReadFromReader(RawTagRead raw)
    {
        string epc = ProductItem.NormalizeEpc(raw.Epc);
        if (string.IsNullOrEmpty(epc)) return;

        Dispatcher.BeginInvoke(() =>
        {
            var matchedProduct = _products.FirstOrDefault(p =>
                string.Equals(p.Epc, epc, StringComparison.OrdinalIgnoreCase));

            if (_scannedMap.TryGetValue(epc, out var existing))
            {
                existing.ReadCount++;
                existing.Rssi = raw.Rssi;
                existing.LastSeen = DateTime.Now;
                if (!string.IsNullOrEmpty(raw.Tid)) existing.Tid = raw.Tid;
                existing.ApplyProduct(matchedProduct);
            }
            else
            {
                var item = new ScannedTagItem
                {
                    Epc = epc,
                    Tid = raw.Tid,
                    Rssi = raw.Rssi,
                    ReadCount = 1,
                    LastSeen = DateTime.Now
                };
                item.ApplyProduct(matchedProduct);
                _scannedMap[epc] = item;
                _scannedTags.Insert(0, item);
                UpdateSpotlight(item);
            }

            if (_auditMap.TryGetValue(epc, out var audit))
            {
                bool newlyFound = !audit.IsFound;
                audit.IsFound = true;
                audit.ReadCount++;
                audit.Rssi = raw.Rssi;
                audit.FoundAt ??= DateTime.Now;
                if (newlyFound)
                {
                    _auditView?.Refresh();
                    UpdateAuditSummary();
                }
            }

            _liveView?.Refresh();
            UpdateLiveKpis();
        });
    }

    // ==================== LIVE SCAN ====================
    private void BtnLiveStartStop_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected)
        {
            var result = MessageBox.Show(
                "ยังไม่ได้เชื่อมต่อเครื่องอ่าน ต้องการเปิดโหมด Simulation เพื่อทดสอบหน้าจอหรือไม่?",
                "ยังไม่ได้เชื่อมต่อ", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes) _reader.EnableSimulation();
            else return;
        }

        if (_reader.IsScanning)
        {
            _reader.StopScan();
            _isAuditScanning = false;
        }
        else
        {
            _isAuditScanning = false;
            _reader.StartScan(() => _products.Where(p => p.HasBoundTag).Select(p => p.Epc).ToList());
        }
        SyncScanButtons();
    }

    private void BtnLiveClear_Click(object sender, RoutedEventArgs e)
    {
        _scannedTags.Clear();
        _scannedMap.Clear();
        UpdateLiveKpis();
        UpdateSpotlight(null);
    }

    private void BtnLiveExport_Click(object sender, RoutedEventArgs e)
    {
        if (_scannedTags.Count == 0)
        {
            MessageBox.Show("ยังไม่มีรายการที่สแกนเพื่อส่งออก", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dlg = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = $"RFID_LiveScan_{DateTime.Now:yyyyMMdd_HHmmss}.csv" };
        if (dlg.ShowDialog() == true)
        {
            _repo.ExportScanCsv(_scannedTags, dlg.FileName);
            MessageBox.Show("Export ไฟล์สำเร็จ", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private bool FilterLiveItem(object obj)
    {
        if (obj is not ScannedTagItem item) return false;
        if (RbLiveFilterMatched?.IsChecked == true) return item.IsMatched;
        if (RbLiveFilterUnknown?.IsChecked == true) return !item.IsMatched;
        return true;
    }

    private void LiveFilter_Changed(object sender, RoutedEventArgs e) => _liveView?.Refresh();

    private void LiveView_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        LiveCardView.Visibility = RbLiveViewCard.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        LiveSpotlightView.Visibility = RbLiveViewSpotlight.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        LiveTableView.Visibility = RbLiveViewTable.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SpotlightListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SpotlightListBox.SelectedItem is ScannedTagItem item)
            UpdateSpotlight(item);
    }

    private void UpdateSpotlight(ScannedTagItem? item)
    {
        if (item == null)
        {
            ImgSpotlight.Source = null;
            TxtSpotlightEmptyIcon.Visibility = Visibility.Visible;
            TxtSpotlightStatus.Text = "READY";
            BadgeSpotlightStatus.Background = new SolidColorBrush(Color.FromRgb(230, 238, 248));
            TxtSpotlightStatus.Foreground = new SolidColorBrush(Color.FromRgb(30, 58, 95));
            TxtSpotlightSku.Text = "-";
            TxtSpotlightName.Text = "รอรับสัญญาณจาก RFID Tag...";
            TxtSpotlightDesc.Text = "เริ่มสแกนแล้ววางสินค้าบนเครื่องอ่าน หรือคลิกรายการทางขวาเพื่อดูรายละเอียด";
            TxtSpotlightEpc.Text = "-";
            TxtSpotlightMeta.Text = "-";
            return;
        }

        ImgSpotlight.Source = LoadBitmapNoLock(item.ImagePath);
        TxtSpotlightEmptyIcon.Visibility = ImgSpotlight.Source == null ? Visibility.Visible : Visibility.Collapsed;
        TxtSpotlightStatus.Text = item.StatusLabel;
        BadgeSpotlightStatus.Background = item.IsMatched
            ? new SolidColorBrush(Color.FromRgb(204, 251, 241))
            : new SolidColorBrush(Color.FromRgb(254, 243, 199));
        TxtSpotlightStatus.Foreground = item.IsMatched
            ? new SolidColorBrush(Color.FromRgb(15, 118, 110))
            : new SolidColorBrush(Color.FromRgb(180, 83, 9));
        TxtSpotlightSku.Text = item.Sku;
        TxtSpotlightName.Text = item.Name;
        TxtSpotlightDesc.Text = item.Description;
        TxtSpotlightEpc.Text = item.Epc;
        TxtSpotlightMeta.Text = $"{item.RssiDisplay} • ×{item.ReadCount}";
    }

    private void UpdateLiveKpis()
    {
        int total = _scannedTags.Count;
        int matched = _scannedTags.Count(t => t.IsMatched);
        TxtKpiTotal.Text = total.ToString();
        TxtKpiMatched.Text = matched.ToString();
        TxtKpiUnknown.Text = (total - matched).ToString();
    }

    // ==================== AUDIT CHECKLIST ====================
    private void BtnAuditStartStop_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected)
        {
            var result = MessageBox.Show(
                "ยังไม่ได้เชื่อมต่อเครื่องอ่าน ต้องการเปิดโหมด Simulation เพื่อทดสอบการตรวจนับหรือไม่?",
                "ยังไม่ได้เชื่อมต่อ", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes) _reader.EnableSimulation();
            else return;
        }

        if (_reader.IsScanning)
        {
            _reader.StopScan();
            _isAuditScanning = false;
        }
        else
        {
            _isAuditScanning = true;
            _reader.StartScan(() => _products.Where(p => p.HasBoundTag).Select(p => p.Epc).ToList());
        }
        SyncScanButtons();
    }

    private void BtnAuditReset_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _auditItems)
        {
            item.IsFound = false;
            item.FoundAt = null;
            item.ReadCount = 0;
        }
        _auditView?.Refresh();
        UpdateAuditSummary();
    }

    private void BtnAuditExport_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = $"RFID_Audit_{DateTime.Now:yyyyMMdd_HHmmss}.csv" };
        if (dlg.ShowDialog() == true)
        {
            _repo.ExportAuditCsv(_auditItems, dlg.FileName);
            MessageBox.Show("Export รายงานตรวจนับสำเร็จ", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private bool FilterAuditItem(object obj)
    {
        if (obj is not AuditItem item) return false;
        if (RbAuditFound?.IsChecked == true) return item.IsFound;
        if (RbAuditMissing?.IsChecked == true) return !item.IsFound;
        return true;
    }

    private void AuditFilter_Changed(object sender, RoutedEventArgs e) => _auditView?.Refresh();

    private void AuditView_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        AuditCardView.Visibility = RbAuditViewCard.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        AuditTableView.Visibility = RbAuditViewTable.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateAuditSummary()
    {
        int total = _auditItems.Count;
        int found = _auditItems.Count(a => a.IsFound);
        int missing = total - found;
        double pct = total == 0 ? 0 : (found * 100.0 / total);

        TxtAuditSummary.Text = $"พบแล้ว {found} / {total} รายการ";
        TxtAuditMissing.Text = $" (ยังขาด {missing} รายการ)";
        TxtAuditPercent.Text = $"{pct:0}%";
        AuditProgressBar.Value = pct;
    }

    // ==================== PRODUCT CATALOG & 1:1 BINDING ====================
    private bool FilterCatalogItem(object obj)
    {
        if (obj is not ProductItem item) return false;
        string q = TxtCatalogSearch?.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(q)) return true;

        return item.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || item.Sku.Contains(q, StringComparison.OrdinalIgnoreCase)
            || item.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
            || item.Epc.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private void TxtCatalogSearch_TextChanged(object sender, TextChangedEventArgs e) => _catalogView?.Refresh();

    private void CatalogListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CatalogListBox.SelectedItem is ProductItem selected)
            LoadProductIntoEditor(selected);
    }

    private void BtnCatalogNew_Click(object sender, RoutedEventArgs e)
    {
        CatalogListBox.SelectedItem = null;
        ResetEditorForNew();
    }

    private void ResetEditorForNew()
    {
        _editingProduct = null;
        _editingImageFileName = string.Empty;
        TxtEditorTitle.Text = "เพิ่มสินค้าใหม่";
        TxtEditSku.Text = $"SKU-{(_products.Count + 1):000}";
        TxtEditName.Text = string.Empty;
        TxtEditDesc.Text = string.Empty;
        TxtEditEpc.Text = string.Empty;
        UpdateEditorImagePreview(string.Empty);
        BtnCatalogDelete.IsEnabled = false;
    }

    private void LoadProductIntoEditor(ProductItem item)
    {
        _editingProduct = item;
        _editingImageFileName = item.ImageFileName;
        TxtEditorTitle.Text = $"แก้ไขสินค้า: {item.Name}";
        TxtEditSku.Text = item.Sku;
        TxtEditName.Text = item.Name;
        TxtEditDesc.Text = item.Description;
        TxtEditEpc.Text = item.Epc;
        UpdateEditorImagePreview(item.ImagePath);
        BtnCatalogDelete.IsEnabled = true;
    }

    private void UpdateEditorImagePreview(string fullPath)
    {
        var bmp = LoadBitmapNoLock(fullPath);
        ImgEditorPreview.Source = bmp;
        TxtEditorNoImg.Visibility = bmp == null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BtnPickImage_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.webp" };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                _editingImageFileName = _repo.ImportImage(dlg.FileName);
                UpdateEditorImagePreview(Path.Combine(_repo.ImagesDirectory, _editingImageFileName));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"โหลดรูปภาพไม่สำเร็จ: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void BtnClearImage_Click(object sender, RoutedEventArgs e)
    {
        _editingImageFileName = string.Empty;
        UpdateEditorImagePreview(string.Empty);
    }

    private async void BtnScanBindTag_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected)
        {
            MessageBox.Show("กรุณาเชื่อมต่อเครื่องอ่านหรือเปิดโหมด Simulation ก่อน", "ยังไม่ได้เชื่อมต่อ", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        BtnScanBindTag.IsEnabled = false;
        BtnScanBindTag.Content = "กำลังอ่าน...";
        try
        {
            var tag = await _reader.ScanSingleTagAsync(3500);
            if (tag != null) TxtEditEpc.Text = tag.Epc;
            else MessageBox.Show("ไม่พบ Tag บนเครื่องอ่าน กรุณาวาง Tag ใกล้ๆ แล้วลองใหม่", "ไม่พบ Tag", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            BtnScanBindTag.IsEnabled = true;
            BtnScanBindTag.Content = "สแกนผูก Tag";
        }
    }

    private void BtnCatalogSave_Click(object sender, RoutedEventArgs e)
    {
        string sku = TxtEditSku.Text.Trim();
        string name = TxtEditName.Text.Trim();
        string desc = TxtEditDesc.Text.Trim();
        string epc = ProductItem.NormalizeEpc(TxtEditEpc.Text);

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("กรุณากรอกชื่อสินค้า", "ข้อมูลไม่ครบ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!string.IsNullOrEmpty(epc))
        {
            var conflict = _products.FirstOrDefault(p =>
                p != _editingProduct && string.Equals(p.Epc, epc, StringComparison.OrdinalIgnoreCase));
            if (conflict != null)
            {
                var confirm = MessageBox.Show(
                    $"Tag EPC ({epc}) ถูกผูกอยู่กับสินค้า \"{conflict.Name}\" ({conflict.Sku}) แล้ว\nต้องการย้าย Tag นี้มาผูกกับสินค้านี้แทนหรือไม่?",
                    "Tag ซ้ำ (1 ต่อ 1)", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
                conflict.Epc = string.Empty;
            }
        }

        if (_editingProduct == null)
        {
            var created = new ProductItem { Sku = sku, Name = name, Description = desc, Epc = epc, ImageFileName = _editingImageFileName };
            _products.Add(created);
            _editingProduct = created;
            CatalogListBox.SelectedItem = created;
        }
        else
        {
            _editingProduct.Sku = sku;
            _editingProduct.Name = name;
            _editingProduct.Description = desc;
            _editingProduct.Epc = epc;
            _editingProduct.ImageFileName = _editingImageFileName;
        }

        _repo.SaveProducts(_products);
        _catalogView?.Refresh();
        RebuildAuditList();
        RefreshLiveMatches();
        MessageBox.Show("บันทึกข้อมูลสินค้าเรียบร้อย", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnCatalogDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_editingProduct == null) return;
        if (MessageBox.Show($"ต้องการลบสินค้า \"{_editingProduct.Name}\" ใช่หรือไม่?", "ยืนยันการลบ", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        _products.Remove(_editingProduct);
        _repo.SaveProducts(_products);
        RebuildAuditList();
        RefreshLiveMatches();
        ResetEditorForNew();
    }

    private void RefreshLiveMatches()
    {
        foreach (var scanned in _scannedTags)
        {
            var matched = _products.FirstOrDefault(p => string.Equals(p.Epc, scanned.Epc, StringComparison.OrdinalIgnoreCase));
            scanned.ApplyProduct(matched);
        }
        _liveView?.Refresh();
        UpdateLiveKpis();
    }

    // ==================== SIMPLE TAG WRITER ====================
    private async void BtnWriterRead_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected)
        {
            MessageBox.Show("กรุณาเชื่อมต่อเครื่องอ่านหรือเปิดโหมด Simulation ก่อน", "ยังไม่ได้เชื่อมต่อ", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        BtnWriterRead.IsEnabled = false;
        BtnWriterRead.Content = "กำลังอ่าน...";
        try
        {
            var tag = await _reader.ScanSingleTagAsync(3500);
            if (tag != null)
            {
                TxtWriterCurrentEpc.Text = tag.Epc;
                TxtWriterTid.Text = tag.Tid;
                if (string.IsNullOrWhiteSpace(TxtWriterNewEpc.Text)) TxtWriterNewEpc.Text = tag.Epc;
                ShowWriterResult(true, $"อ่าน Tag สำเร็จ (EPC: {tag.Epc}) — ล็อก TID Filter ให้อัตโนมัติแล้ว");
            }
            else ShowWriterResult(false, "ไม่พบ Tag บนเครื่องอ่าน");
        }
        finally
        {
            BtnWriterRead.IsEnabled = true;
            BtnWriterRead.Content = "อ่าน Tag ปัจจุบัน";
        }
    }

    private void TxtWriterNewEpc_TextChanged(object sender, TextChangedEventArgs e)
    {
        string clean = ProductItem.NormalizeEpc(TxtWriterNewEpc.Text);
        int words = clean.Length / 4;
        bool valid = clean.Length > 0 && clean.Length % 4 == 0 && NativeUhfApi.HexToBytes(clean).Length > 0;
        TxtWriterHexHint.Text = valid
            ? $"ความยาว: {clean.Length} หลัก ({words} Words) • พร้อมเขียน"
            : $"ความยาว: {clean.Length} หลัก • ต้องเป็นเลข Hex หาร 4 ลงตัว";
    }

    private void BtnWriterGen24_Click(object sender, RoutedEventArgs e)
    {
        byte[] bytes = new byte[12];
        Random.Shared.NextBytes(bytes);
        bytes[0] = 0xE2;
        bytes[1] = 0x80;
        TxtWriterNewEpc.Text = Convert.ToHexString(bytes);
    }

    private async void BtnWriterWrite_Click(object sender, RoutedEventArgs e)
    {
        string newEpc = ProductItem.NormalizeEpc(TxtWriterNewEpc.Text);
        string tidFilter = ProductItem.NormalizeEpc(TxtWriterTid.Text);
        bool autoPc = ChkWriterAutoPc.IsChecked == true;

        BtnWriterWrite.IsEnabled = false;
        BtnWriterWrite.Content = "กำลังเขียน...";
        try
        {
            var (success, message) = await _reader.WriteEpcSafeAsync(tidFilter, newEpc, autoPc);
            ShowWriterResult(success, message);
            if (success) TxtWriterCurrentEpc.Text = newEpc;
        }
        finally
        {
            BtnWriterWrite.IsEnabled = true;
            BtnWriterWrite.Content = "เขียนลง Tag";
        }
    }

    private void ShowWriterResult(bool success, string message)
    {
        WriterResultBanner.Visibility = Visibility.Visible;
        WriterResultBanner.Background = success
            ? new SolidColorBrush(Color.FromRgb(240, 253, 250))
            : new SolidColorBrush(Color.FromRgb(254, 242, 242));
        TxtWriterResult.Foreground = success
            ? new SolidColorBrush(Color.FromRgb(15, 118, 110))
            : new SolidColorBrush(Color.FromRgb(185, 28, 28));
        TxtWriterResult.Text = message;
    }

    // ==================== IT & ENGINEERING TOOLS ====================
    private (byte bank, int ptr, int len, string hex) GetItFilter()
    {
        byte bank = (byte)(CmbItFilterBank.SelectedIndex + 1);
        int.TryParse(TxtItFilterPtr.Text, out int ptr);
        int.TryParse(TxtItFilterLen.Text, out int len);
        return (bank, ptr, len, TxtItFilterData.Text.Trim());
    }

    private void BtnItRead_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItRwStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        byte bank = (byte)CmbItRwBank.SelectedIndex;
        int.TryParse(TxtItRwPtr.Text, out int ptr);
        int.TryParse(TxtItRwLen.Text, out int len);
        var f = GetItFilter();

        if (_reader.IsSimulationMode)
        {
            TxtItRwData.Text = "E2806894000040206C830001";
            TxtItRwStatus.Text = "[Simulation] Read success";
            return;
        }

        string? res = NativeUhfApi.ReadData(bank, ptr, len, TxtItRwPwd.Text.Trim(), f.bank, f.ptr, f.len, f.hex);
        if (res != null) { TxtItRwData.Text = res; TxtItRwStatus.Text = "Read success"; }
        else TxtItRwStatus.Text = "Read failure";
    }

    private void BtnItWrite_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItRwStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        byte bank = (byte)CmbItRwBank.SelectedIndex;
        int.TryParse(TxtItRwPtr.Text, out int ptr);
        int.TryParse(TxtItRwLen.Text, out int len);
        var f = GetItFilter();

        if (_reader.IsSimulationMode) { TxtItRwStatus.Text = "[Simulation] Write success"; return; }
        bool ok = NativeUhfApi.WriteData(bank, ptr, len, TxtItRwData.Text.Trim(), TxtItRwPwd.Text.Trim(), f.bank, f.ptr, f.len, f.hex);
        TxtItRwStatus.Text = ok ? "Write success" : "Write failure";
    }

    private void BtnItBlockWrite_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItRwStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        byte bank = (byte)CmbItRwBank.SelectedIndex;
        int.TryParse(TxtItRwPtr.Text, out int ptr);
        int.TryParse(TxtItRwLen.Text, out int len);
        var f = GetItFilter();

        if (_reader.IsSimulationMode) { TxtItRwStatus.Text = "[Simulation] BlockWrite success"; return; }
        bool ok = NativeUhfApi.BlockWriteData(bank, ptr, len, TxtItRwData.Text.Trim(), TxtItRwPwd.Text.Trim(), f.bank, f.ptr, f.len, f.hex);
        TxtItRwStatus.Text = ok ? "BlockWrite success" : "BlockWrite failure";
    }

    private void BtnItBlockErase_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItRwStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        byte bank = (byte)CmbItRwBank.SelectedIndex;
        int.TryParse(TxtItRwPtr.Text, out int ptr);
        int.TryParse(TxtItRwLen.Text, out int len);
        var f = GetItFilter();

        if (_reader.IsSimulationMode) { TxtItRwStatus.Text = "[Simulation] BlockErase success"; return; }
        bool ok = NativeUhfApi.BlockEraseData(bank, ptr, len, TxtItRwPwd.Text.Trim(), f.bank, f.ptr, f.len, f.hex);
        TxtItRwStatus.Text = ok ? "BlockErase success" : "BlockErase failure";
    }

    private void BtnItGetRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtItConfigStatus.Text = "[Simulation] Region: China 920-925 MHz"; return; }
        if (NativeUhfApi.GetRegion(out byte r)) TxtItConfigStatus.Text = $"Current Region Code: {r}";
        else TxtItConfigStatus.Text = "GetRegion failed";
    }

    private void BtnItSetRegion_Click(object sender, RoutedEventArgs e)
    {
        if (CmbItRegion.SelectedItem is ComboBoxItem item && byte.TryParse(item.Tag?.ToString(), out byte r))
        {
            if (_reader.IsSimulationMode) { TxtItConfigStatus.Text = $"[Simulation] Set Region {r} OK"; return; }
            TxtItConfigStatus.Text = NativeUhfApi.SetRegion(r) ? "SetRegion success" : "SetRegion failed";
        }
    }

    private void BtnItGetPower_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtItPower.Text = _reader.CurrentPowerDbm.ToString(); TxtItConfigStatus.Text = "[Simulation] GetPower OK"; return; }
        if (NativeUhfApi.GetPower(out byte p)) { TxtItPower.Text = p.ToString(); TxtItConfigStatus.Text = $"Current Power: {p} dBm"; }
        else TxtItConfigStatus.Text = "GetPower failed";
    }

    private void BtnItSetPower_Click(object sender, RoutedEventArgs e)
    {
        if (byte.TryParse(TxtItPower.Text.Trim(), out byte p))
            TxtItConfigStatus.Text = _reader.SetPower(p) ? $"SetPower {p} dBm success" : "SetPower failed";
    }

    private void BtnItApplyFlags_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtItConfigStatus.Text = "[Simulation] Flags applied"; return; }
        bool ok1 = NativeUhfApi.SetFastId(ChkItFastId.IsChecked == true);
        bool ok2 = NativeUhfApi.SetTagFocus(ChkItTagFocus.IsChecked == true);
        bool ok3 = NativeUhfApi.SetEpcTidMode(ChkItEpcTid.IsChecked == true);
        TxtItConfigStatus.Text = (ok1 && ok2 && ok3) ? "Flags updated" : "Some flags failed to update";
    }

    private void BtnItFactoryReset_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtItConfigStatus.Text = "[Simulation] Factory Reset OK"; return; }
        TxtItConfigStatus.Text = NativeUhfApi.ResetFactoryDefault() ? "Factory Reset success" : "Factory Reset failed";
    }

    private void BtnItLock_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItLockStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        if (_reader.IsSimulationMode) { TxtItLockStatus.Text = "[Simulation] Lock/Unlock executed"; return; }

        // Standard Gen2 20-bit lock payload packed into 3 bytes (mask + action)
        byte[] lockBuf = new byte[3];
        int bank = CmbItLockBank.SelectedIndex; // 0:Kill, 1:Access, 2:EPC, 3:TID, 4:User
        int act = CmbItLockAction.SelectedIndex; // 0:Open, 1:Lock, 2:Permalock
        int shift = (4 - bank) * 2;
        int mask = 0x3 << shift;
        int action = (act == 0 ? 0x0 : act == 1 ? 0x2 : 0x3) << shift;
        int payload = (mask << 10) | action;
        lockBuf[0] = (byte)((payload >> 16) & 0xFF);
        lockBuf[1] = (byte)((payload >> 8) & 0xFF);
        lockBuf[2] = (byte)(payload & 0xFF);

        bool ok = NativeUhfApi.LockTag(TxtItLockPwd.Text.Trim(), lockBuf);
        TxtItLockStatus.Text = ok ? "Lock/Unlock success" : "Lock/Unlock failed";
    }

    private void BtnItKill_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItLockStatus.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        if (MessageBox.Show("คำเตือน: Kill Tag จะทำให้ Tag ใช้งานไม่ได้อีกเลย ยืนยันหรือไม่?", "Kill Tag", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        if (_reader.IsSimulationMode) { TxtItLockStatus.Text = "[Simulation] Kill Tag executed"; return; }
        bool ok = NativeUhfApi.KillTag(TxtItLockPwd.Text.Trim());
        TxtItLockStatus.Text = ok ? "Kill Tag success" : "Kill Tag failed";
    }

    private void BtnItRefreshInfo_Click(object sender, RoutedEventArgs e)
    {
        string tempStr = _reader.IsSimulationMode
            ? "36 °C (Simulated)"
            : (NativeUhfApi.GetModuleTemperature(out int t) ? $"{t} °C" : "N/A");
        string hwVer = _reader.IsSimulationMode ? "R3S-SIM-HW v1.0" : NativeUhfApi.GetHardwareVersion();
        string swVer = _reader.IsSimulationMode ? "R3S-SIM-FW v2.0" : NativeUhfApi.GetSoftwareVersion();

        TxtItInfoOutput.Text =
            $"Connection Mode : {_reader.ActiveConnection}\r\n" +
            $"Hardware Ver    : {hwVer}\r\n" +
            $"Software Ver    : {swVer}\r\n" +
            $"Power Output    : {_reader.CurrentPowerDbm} dBm\r\n" +
            $"Module Temp     : {tempStr}\r\n" +
            $"Data Directory  : {_repo.DataDirectory}\r\n" +
            $"Registered Tags : {_products.Count(p => p.HasBoundTag)} / {_products.Count}";
    }

    private async void BtnItMarginTest_Click(object sender, RoutedEventArgs e)
    {
        if (!_reader.IsConnected) { TxtItMarginResult.Text = "กรุณาเชื่อมต่อเครื่องอ่านก่อน"; return; }
        int hits = 0;
        for (int i = 0; i < 10; i++)
        {
            var tag = await _reader.ScanSingleTagAsync(300);
            if (tag != null) hits++;
        }
        TxtItMarginResult.Text = $"Result: {hits}/10 reads succeeded ({hits * 10}%) at {_reader.CurrentPowerDbm} dBm";
    }

    private void BtnItPickFw_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Firmware Binary|*.bin;*.hex" };
        if (dlg.ShowDialog() == true)
            TxtItFwPath.Text = $"Selected: {dlg.FileName}";
    }

    // ==================== HF (13.56 MHz) & USER SETTING / HID ====================
    private void BtnHfOn_Click(object sender, RoutedEventArgs e)
        => TxtHfStatus.Text = _reader.IsSimulationMode ? "[Simulation] HF RF On" : (NativeUhfApi.HfTurnOn() ? "HF RF On success" : "HF RF On failed");

    private void BtnHfOff_Click(object sender, RoutedEventArgs e)
        => TxtHfStatus.Text = _reader.IsSimulationMode ? "[Simulation] HF RF Off" : (NativeUhfApi.HfTurnOff() ? "HF RF Off success" : "HF RF Off failed");

    private void BtnHfVer_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtHfStatus.Text = "[Simulation] HF Version: 1.0"; return; }
        string? ver = NativeUhfApi.HfGetVersion();
        TxtHfStatus.Text = ver != null ? $"HF Version: {ver}" : "Get HF Version failed (ตรวจสอบว่ารุ่นเครื่องรองรับ HF)";
    }

    private void BtnHf14443Activate_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtHf14443Uid.Text = "04A1B2C3"; TxtHfStatus.Text = "[Simulation] 14443A UID: 04A1B2C3"; return; }
        string? uid = NativeUhfApi.HfActivate14443A();
        if (uid != null) { TxtHf14443Uid.Text = uid; TxtHfStatus.Text = $"14443A Card Found: {uid}"; }
        else TxtHfStatus.Text = "ไม่พบบัตร ISO14443A";
    }

    private void BtnHf14443Read_Click(object sender, RoutedEventArgs e)
    {
        if (!byte.TryParse(TxtHf14443Block.Text.Trim(), out byte block)) return;
        if (_reader.IsSimulationMode) { TxtHf14443Data.Text = "00112233445566778899AABBCCDDEEFF"; TxtHfStatus.Text = "[Simulation] Read 14443A Block OK"; return; }
        if (!NativeUhfApi.HfAuth14443A(block, TxtHf14443Key.Text.Trim())) { TxtHfStatus.Text = "14443A Auth failed"; return; }
        string? data = NativeUhfApi.HfReadBlock14443A(block);
        if (data != null) { TxtHf14443Data.Text = data; TxtHfStatus.Text = $"Read Block {block} success"; }
        else TxtHfStatus.Text = "Read Block failed";
    }

    private void BtnHf14443Write_Click(object sender, RoutedEventArgs e)
    {
        if (!byte.TryParse(TxtHf14443Block.Text.Trim(), out byte block)) return;
        if (_reader.IsSimulationMode) { TxtHfStatus.Text = "[Simulation] Write 14443A Block OK"; return; }
        if (!NativeUhfApi.HfAuth14443A(block, TxtHf14443Key.Text.Trim())) { TxtHfStatus.Text = "14443A Auth failed"; return; }
        bool ok = NativeUhfApi.HfWriteBlock14443A(block, TxtHf14443Data.Text.Trim());
        TxtHfStatus.Text = ok ? $"Write Block {block} success" : "Write Block failed (ต้องเป็น Hex 32 หลัก = 16 bytes)";
    }

    private void BtnHf15693Inv_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { TxtHf15693Uid.Text = "E004010012345678"; TxtHfStatus.Text = "[Simulation] 15693 UID: E004010012345678"; return; }
        string? uid = NativeUhfApi.HfInventory15693();
        if (uid != null) { TxtHf15693Uid.Text = uid; TxtHfStatus.Text = $"15693 Tag Found: {uid}"; }
        else TxtHfStatus.Text = "ไม่พบ Tag ISO15693";
    }

    private void BtnHf15693Read_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(TxtHf15693Block.Text.Trim(), out int block)) return;
        if (_reader.IsSimulationMode) { TxtHf15693Data.Text = "AABBCCDD"; TxtHfStatus.Text = "[Simulation] Read 15693 Block OK"; return; }
        string? data = NativeUhfApi.HfRead15693(TxtHf15693Uid.Text.Trim(), block);
        if (data != null) { TxtHf15693Data.Text = data; TxtHfStatus.Text = $"Read 15693 Block {block} success"; }
        else TxtHfStatus.Text = "Read 15693 Block failed";
    }

    private void BtnHf15693Write_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(TxtHf15693Block.Text.Trim(), out int block)) return;
        if (_reader.IsSimulationMode) { TxtHfStatus.Text = "[Simulation] Write 15693 Block OK"; return; }
        bool ok = NativeUhfApi.HfWrite15693(TxtHf15693Uid.Text.Trim(), block, TxtHf15693Data.Text.Trim());
        TxtHfStatus.Text = ok ? $"Write 15693 Block {block} success" : "Write 15693 Block failed";
    }

    private void BtnUserGetBeep_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { ChkUserBeep.IsChecked = true; TxtUserSettingStatus.Text = "[Simulation] Beep: On"; return; }
        if (NativeUhfApi.GetBeep(out bool on)) { ChkUserBeep.IsChecked = on; TxtUserSettingStatus.Text = $"Beep: {(on ? "On" : "Off")}"; }
        else TxtUserSettingStatus.Text = "GetBeep failed";
    }

    private void BtnUserSetBeep_Click(object sender, RoutedEventArgs e)
    {
        bool on = ChkUserBeep.IsChecked == true;
        if (_reader.IsSimulationMode) { TxtUserSettingStatus.Text = $"[Simulation] Set Beep {(on ? "On" : "Off")}"; return; }
        TxtUserSettingStatus.Text = NativeUhfApi.SetBeep(on) ? $"Set Beep {(on ? "On" : "Off")} success" : "SetBeep failed";
    }

    private void BtnUserGetMode_Click(object sender, RoutedEventArgs e)
    {
        if (_reader.IsSimulationMode) { CmbUserWorkMode.SelectedIndex = 0; TxtUserSettingStatus.Text = "[Simulation] WorkMode: Command (0)"; return; }
        if (NativeUhfApi.GetWorkMode(out byte mode))
        {
            if (mode < CmbUserWorkMode.Items.Count) CmbUserWorkMode.SelectedIndex = mode;
            TxtUserSettingStatus.Text = $"Current WorkMode: {mode}";
        }
        else TxtUserSettingStatus.Text = "GetWorkMode failed";
    }

    private void BtnUserSetMode_Click(object sender, RoutedEventArgs e)
    {
        if (CmbUserWorkMode.SelectedItem is ComboBoxItem item && byte.TryParse(item.Tag?.ToString(), out byte mode))
        {
            if (_reader.IsSimulationMode) { TxtUserSettingStatus.Text = $"[Simulation] Set WorkMode {mode} OK"; return; }
            TxtUserSettingStatus.Text = NativeUhfApi.SetWorkMode(mode) ? $"Set WorkMode {mode} success" : "SetWorkMode failed";
        }
    }

    // ==================== HELPERS ====================
    private static BitmapImage? LoadBitmapNoLock(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.DecodePixelWidth = 600;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    private void Window_Closing(object sender, CancelEventArgs e) => _reader.Dispose();
}
