using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DanchiManager.Models;

public partial class ParkingSlot : ObservableObject
{
    [ObservableProperty] private int _no;
    [ObservableProperty] private string _occupant = "空き";
    [ObservableProperty] private string _carNo = "";
    [ObservableProperty] private bool _isInvalid;

    public bool IsDisabled => IsInvalid;
    public bool IsVacant => !IsInvalid && (string.IsNullOrWhiteSpace(Occupant) || Occupant is "空き" or "利用不可");

    partial void OnIsInvalidChanged(bool value)
    {
        if (value)
        {
            if (string.IsNullOrWhiteSpace(Occupant) || Occupant == "空き")
                Occupant = "利用不可";
        }
        else if (Occupant == "利用不可")
        {
            Occupant = "空き";
        }
        OnPropertyChanged(nameof(IsDisabled));
        OnPropertyChanged(nameof(IsVacant));
        NotifyLinkState();
    }

    // 部屋との紐付け。棟は ID で覚えるので棟名を変えても外れない。部屋は部屋番号で覚える（部屋に ID は無い）
    [ObservableProperty] private string _buildingId = "";
    [ObservableProperty] private string _roomNo = "";

    // 一覧の選択肢。画面を開いたときに ParkingViewModel が入れる
    [property: JsonIgnore] [ObservableProperty] private IReadOnlyList<BuildingChoice> _buildingChoices = [];
    [property: JsonIgnore] [ObservableProperty] private IReadOnlyList<string> _roomChoices = [];
    [JsonIgnore] public Func<string, IReadOnlyList<string>>? RoomChoicesFor { get; set; }
    [JsonIgnore] public Func<string, string, string>? ResidentNameFor { get; set; }
    bool _loadingLink;

    [JsonIgnore] public bool CanEditLink => !IsInvalid;
    [JsonIgnore] public bool CanEditRoom => !IsInvalid && BuildingId.Length > 0;

    public void BeginLoadLink() => _loadingLink = true;
    public void EndLoadLink()
    {
        _loadingLink = false;
        RefreshRoomChoices();
        NotifyLinkState();
    }

    partial void OnBuildingIdChanged(string? oldValue, string newValue)
    {
        if (newValue is null) { BuildingId = ""; return; }
        if (_loadingLink) return;
        if (oldValue != newValue)
            RoomNo = "";
        RefreshRoomChoices();
        NotifyLinkState();
    }

    partial void OnRoomNoChanged(string value)
    {
        if (value is null) { RoomNo = ""; return; }
        if (_loadingLink || value.Length == 0 || string.IsNullOrEmpty(BuildingId) || ResidentNameFor is null) return;
        // 使用者が空欄か「空き」のときだけ、部屋の住人名を入れる
        if (!string.IsNullOrWhiteSpace(Occupant) && Occupant != "空き") return;
        var name = ResidentNameFor(BuildingId, value);
        if (!string.IsNullOrWhiteSpace(name))
            Occupant = name;
    }

    void RefreshRoomChoices()
    {
        if (BuildingId.Length == 0 || RoomChoicesFor is null)
        {
            RoomChoices = [];
            return;
        }
        var rooms = RoomChoicesFor(BuildingId).ToList();
        // 部屋並びの編集で無くなった部屋番号も、保存済みなら消さずに表示する
        if (RoomNo.Length > 0 && !rooms.Contains(RoomNo))
            rooms.Add(RoomNo);
        RoomChoices = rooms;
    }


    // 利用開始日。yyyy/MM/dd で保存する。空欄可
    [ObservableProperty] private string _startDate = "";

    public static bool TryNormalizeDate(string? input, out string normalized)
    {
        normalized = "";
        var text = (input ?? "").Trim();
        if (text.Length == 0) return true;
        string[] formats = ["yyyy/M/d", "yyyyMMdd", "yyyy-M-d"];
        if (!DateTime.TryParseExact(text, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
            return false;
        normalized = date.ToString("yyyy/MM/dd", System.Globalization.CultureInfo.InvariantCulture);
        return true;
    }

    void NotifyLinkState()
    {
        OnPropertyChanged(nameof(CanEditLink));
        OnPropertyChanged(nameof(CanEditRoom));
    }
}

public partial class ParkingLot : ObservableObject
{
    [ObservableProperty] private string _id = Guid.NewGuid().ToString("N");
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private int _fee = 5000;
    public System.Collections.ObjectModel.ObservableCollection<ParkingSlot> Slots { get; } = [];

    public int OccupiedCount => Slots.Count(s => !s.IsInvalid && !s.IsVacant);

    public bool Normalize()
    {
        var changed = false;
        foreach (var s in Slots)
        {
            if (s.No == 0 || s.Occupant == "利用不可")
            {
                if (!s.IsInvalid)
                {
                    s.IsInvalid = true;
                    changed = true;
                }
            }
        }
        var n = 1;
        foreach (var s in Slots)
        {
            if (s.No != n)
            {
                s.No = n;
                changed = true;
            }
            n++;
        }
        return changed;
    }
}

public sealed record BuildingChoice(string Id, string Name);
