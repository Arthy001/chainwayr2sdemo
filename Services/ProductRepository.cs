using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChainwayR3SDemo.Models;

namespace ChainwayR3SDemo.Services;

public class ProductRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string DataDirectory { get; }
    public string ImagesDirectory { get; }
    public string ProductsFilePath { get; }

    public ProductRepository()
    {
        DataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        ImagesDirectory = Path.Combine(DataDirectory, "Images");
        ProductsFilePath = Path.Combine(DataDirectory, "products.json");

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(ImagesDirectory);
    }

    public List<ProductItem> LoadProducts()
    {
        if (!File.Exists(ProductsFilePath))
        {
            var sample = CreateSampleProducts();
            SaveProducts(sample);
            return sample;
        }

        try
        {
            string json = File.ReadAllText(ProductsFilePath, Encoding.UTF8);
            var list = JsonSerializer.Deserialize<List<ProductItem>>(json, JsonOptions);
            return list ?? new List<ProductItem>();
        }
        catch
        {
            return new List<ProductItem>();
        }
    }

    public void SaveProducts(IEnumerable<ProductItem> products)
    {
        Directory.CreateDirectory(DataDirectory);
        string json = JsonSerializer.Serialize(products.ToList(), JsonOptions);
        File.WriteAllText(ProductsFilePath, json, Encoding.UTF8);
    }

    public string ImportImage(string sourceFilePath)
    {
        Directory.CreateDirectory(ImagesDirectory);
        string ext = Path.GetExtension(sourceFilePath);
        if (string.IsNullOrWhiteSpace(ext)) ext = ".png";

        string fileName = $"img_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}{ext}";
        string destPath = Path.Combine(ImagesDirectory, fileName);
        File.Copy(sourceFilePath, destPath, overwrite: true);
        return fileName;
    }

    public void ExportScanCsv(IEnumerable<ScannedTagItem> items, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Status,SKU,Product Name,Description,EPC,Read Count,RSSI (dBm),Last Seen");
        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                Csv(item.StatusLabel),
                Csv(item.Sku),
                Csv(item.Name),
                Csv(item.Description),
                Csv($"=\"{item.Epc}\""),
                item.ReadCount,
                item.Rssi.ToString("0.0"),
                Csv(item.LastSeenDisplay)));
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public void ExportAuditCsv(IEnumerable<AuditItem> items, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Audit Status,SKU,Product Name,Description,EPC,Read Count,Found At");
        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                Csv(item.StatusBadge),
                Csv(item.Sku),
                Csv(item.Name),
                Csv(item.Description),
                Csv($"=\"{item.Epc}\""),
                item.ReadCount,
                Csv(item.FoundAtDisplay)));
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string Csv(string? value)
    {
        string v = value ?? string.Empty;
        if (v.Contains(',') || v.Contains('"') || v.Contains('\n') || v.Contains('\r'))
        {
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }
        return v;
    }

    private List<ProductItem> CreateSampleProducts()
    {
        var items = new List<(string sku, string name, string desc, string epc, string file, Color c1, Color c2, string tag)>
        {
            ("SKU-001", "Smart Watch Pro X", "นาฬิกาอัจฉริยะหน้าจอ AMOLED กันน้ำ 5ATM สำหรับเดโม่สินค้าราคาสูง", "E2806894000040206C830001", "sample_watch.png", Color.FromRgb(30, 64, 175), Color.FromRgb(59, 130, 246), "WATCH"),
            ("SKU-002", "Wireless Headset Studio", "หูฟังไร้สายตัดเสียงรบกวน ANC แบตเตอรี่ 40 ชม. พร้อมเคสชาร์จ", "E2806894000040206C830002", "sample_headset.png", Color.FromRgb(15, 118, 110), Color.FromRgb(20, 184, 166), "AUDIO"),
            ("SKU-003", "Business Laptop 14\"", "โน้ตบุ๊กสำนักงานสำหรับเดโม่ระบบตรวจนับทรัพย์สิน IT (Asset Tracking)", "E2806894000040206C830003", "sample_laptop.png", Color.FromRgb(88, 28, 135), Color.FromRgb(147, 51, 234), "ASSET"),
            ("SKU-004", "Premium Denim Jacket", "แจ็คเก็ตยีนส์คอลเลกชันใหม่ สำหรับเดโม่ระบบคลังสินค้าและหน้าร้านค้าปลีก", "ABCD5605", "sample_jacket.png", Color.FromRgb(180, 83, 9), Color.FromRgb(245, 158, 11), "RETAIL")
        };

        var result = new List<ProductItem>();
        foreach (var s in items)
        {
            string imgPath = Path.Combine(ImagesDirectory, s.file);
            if (!File.Exists(imgPath))
            {
                CreateSamplePlaceholderPng(imgPath, s.c1, s.c2, s.tag, s.sku);
            }

            result.Add(new ProductItem
            {
                Sku = s.sku,
                Name = s.name,
                Description = s.desc,
                Epc = s.epc,
                ImageFileName = s.file
            });
        }
        return result;
    }

    private static void CreateSamplePlaceholderPng(string path, Color start, Color end, string badge, string subtitle)
    {
        try
        {
            const int w = 480;
            const int h = 360;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var bg = new LinearGradientBrush(start, end, 45);
                dc.DrawRoundedRectangle(bg, null, new Rect(0, 0, w, h), 0, 0);

                var circleBrush = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255));
                dc.DrawEllipse(circleBrush, null, new Point(w - 70, 60), 110, 110);
                dc.DrawEllipse(circleBrush, null, new Point(60, h - 40), 90, 90);

                var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                var titleText = new FormattedText(
                    badge,
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    48,
                    Brushes.White,
                    1.0);
                dc.DrawText(titleText, new Point((w - titleText.Width) / 2, (h - titleText.Height) / 2 - 18));

                var subTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                var subText = new FormattedText(
                    subtitle,
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    subTypeface,
                    20,
                    new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                    1.0);
                dc.DrawText(subText, new Point((w - subText.Width) / 2, (h - titleText.Height) / 2 + 44));
            }

            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = File.Create(path);
            encoder.Save(fs);
        }
        catch
        {
            // Ignore placeholder generation errors
        }
    }
}
