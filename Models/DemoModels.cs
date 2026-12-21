using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace ChainwayR3SDemo.Models;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}

public class ProductItem : ObservableObject
{
    private string _id = Guid.NewGuid().ToString("N")[..8];
    private string _sku = string.Empty;
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _epc = string.Empty;
    private string _imageFileName = string.Empty;

    public string Id { get => _id; set => SetProperty(ref _id, value); }
    public string Sku { get => _sku; set => SetProperty(ref _sku, value); }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }

    public string Epc
    {
        get => _epc;
        set
        {
            if (SetProperty(ref _epc, NormalizeEpc(value)))
            {
                OnPropertyChanged(nameof(HasBoundTag));
                OnPropertyChanged(nameof(BoundTagLabel));
            }
        }
    }

    public string ImageFileName
    {
        get => _imageFileName;
        set
        {
            if (SetProperty(ref _imageFileName, value))
            {
                OnPropertyChanged(nameof(ImagePath));
                OnPropertyChanged(nameof(HasImage));
            }
        }
    }

    [JsonIgnore]
    public string ImagePath => string.IsNullOrWhiteSpace(ImageFileName)
        ? string.Empty
        : Path.Combine(AppContext.BaseDirectory, "Data", "Images", ImageFileName);

    [JsonIgnore]
    public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath) && File.Exists(ImagePath);

    [JsonIgnore]
    public bool HasBoundTag => !string.IsNullOrWhiteSpace(Epc);

    [JsonIgnore]
    public string BoundTagLabel => HasBoundTag ? Epc : "ยังไม่ได้ผูก Tag";

    public static string NormalizeEpc(string? raw)
        => (raw ?? string.Empty).Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();
}

public class ScannedTagItem : ObservableObject
{
    private string _epc = string.Empty;
    private string _tid = string.Empty;
    private double _rssi = -60;
    private int _readCount = 1;
    private DateTime _lastSeen = DateTime.Now;
    private bool _isMatched;
    private string _sku = "-";
    private string _name = "Unknown Tag";
    private string _description = "Tag นี้ยังไม่ได้ลงทะเบียนผูกกับสินค้าในระบบ";
    private string _imagePath = string.Empty;

    public string Epc { get => _epc; set => SetProperty(ref _epc, value); }
    public string Tid { get => _tid; set => SetProperty(ref _tid, value); }

    public double Rssi
    {
        get => _rssi;
        set
        {
            if (SetProperty(ref _rssi, value))
                OnPropertyChanged(nameof(RssiDisplay));
        }
    }

    public int ReadCount { get => _readCount; set => SetProperty(ref _readCount, value); }

    public DateTime LastSeen
    {
        get => _lastSeen;
        set
        {
            if (SetProperty(ref _lastSeen, value))
                OnPropertyChanged(nameof(LastSeenDisplay));
        }
    }

    public bool IsMatched
    {
        get => _isMatched;
        set
        {
            if (SetProperty(ref _isMatched, value))
                OnPropertyChanged(nameof(StatusLabel));
        }
    }

    public string Sku { get => _sku; set => SetProperty(ref _sku, value); }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string ImagePath { get => _imagePath; set => SetProperty(ref _imagePath, value); }

    public string StatusLabel => IsMatched ? "MATCHED" : "UNKNOWN";
    public string RssiDisplay => $"{Rssi:0.0} dBm";
    public string LastSeenDisplay => LastSeen.ToString("HH:mm:ss");

    public void ApplyProduct(ProductItem? product)
    {
        if (product != null)
        {
            IsMatched = true;
            Sku = string.IsNullOrWhiteSpace(product.Sku) ? "-" : product.Sku;
            Name = product.Name;
            Description = product.Description;
            ImagePath = product.ImagePath;
        }
        else
        {
            IsMatched = false;
            Sku = "-";
            Name = "Unknown Tag";
            Description = "Tag นี้ยังไม่ได้ลงทะเบียนผูกกับสินค้าในระบบ";
            ImagePath = string.Empty;
        }
    }
}

public class AuditItem : ObservableObject
{
    private bool _isFound;
    private DateTime? _foundAt;
    private int _readCount;
    private double _rssi;

    public ProductItem Product { get; }

    public AuditItem(ProductItem product)
    {
        Product = product;
    }

    public string Sku => Product.Sku;
    public string Name => Product.Name;
    public string Description => Product.Description;
    public string Epc => Product.Epc;
    public string ImagePath => Product.ImagePath;

    public bool IsFound
    {
        get => _isFound;
        set
        {
            if (SetProperty(ref _isFound, value))
            {
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(StatusBadge));
            }
        }
    }

    public DateTime? FoundAt
    {
        get => _foundAt;
        set
        {
            if (SetProperty(ref _foundAt, value))
                OnPropertyChanged(nameof(FoundAtDisplay));
        }
    }

    public int ReadCount { get => _readCount; set => SetProperty(ref _readCount, value); }
    public double Rssi { get => _rssi; set => SetProperty(ref _rssi, value); }

    public string StatusText => IsFound ? "พบแล้ว (Found)" : "ยังไม่พบ (Missing)";
    public string StatusBadge => IsFound ? "FOUND" : "MISSING";
    public string FoundAtDisplay => FoundAt.HasValue ? FoundAt.Value.ToString("HH:mm:ss") : "-";
}
