using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DanchiManager.Models;

namespace DanchiManager.ViewModels;

public sealed class FloorRowViewModel
{
    public ObservableCollection<RoomCardViewModel> Cards { get; } = [];

    // 行の枠数（連続する空き枠をまとめても列幅が変わらないよう、カード数ではなく枠数で幅を決める）
    public int SlotCount { get; set; }
}

public partial class RoomCardViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRoom))]
    [NotifyPropertyChangedFor(nameof(IsVacant))]
    [NotifyPropertyChangedFor(nameof(IsHospital))]
    [NotifyPropertyChangedFor(nameof(ShowDetails))]
    private bool _isPlaceholder;
    [ObservableProperty] private bool _isSelected;

    // 表示位置。連続する割り当て無し枠は1枚のカードにまとめて ColumnSpan 枠分の幅で描く
    public int Column { get; set; }
    public int ColumnSpan { get; set; } = 1;
    public bool IsUnassigned { get; set; }
    public bool IsClickable => HasRoom || IsUnassigned;
    public int FloorLevel { get; set; }
    [ObservableProperty] private string _slotLabel = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRoom))]
    [NotifyPropertyChangedFor(nameof(IsVacant))]
    [NotifyPropertyChangedFor(nameof(IsHospital))]
    [NotifyPropertyChangedFor(nameof(ShowDetails))]
    private RoomRecord? _room;

    public bool HasRoom => Room is not null && !IsPlaceholder;
    public bool IsVacant => Room?.Vacancy == VacancyFlag.Vacant;
    public bool IsHospital => Room?.Vacancy == VacancyFlag.Hospital;
    public bool ShowDetails => HasRoom && !IsVacant;
}
