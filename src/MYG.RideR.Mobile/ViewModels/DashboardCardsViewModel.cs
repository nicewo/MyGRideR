using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Mobile.Services;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class DashboardCardsViewModel : ObservableObject
{
    private IReadOnlyList<DashboardCard> _cards = DashboardCardSettings.Load();

    public ObservableCollection<DashboardCardRow> Rows { get; } = [];

    public DashboardCardsViewModel() => Rebuild();

    [RelayCommand]
    private void Reset()
    {
        _cards = DashboardCards.Default();
        DashboardCardSettings.Save(_cards);
        Rebuild();
    }

    private void Rebuild()
    {
        Rows.Clear();
        foreach (var card in _cards)
            Rows.Add(new DashboardCardRow(card, SetVisible, Move, CycleSize));
        UpdateMoveButtons();
    }

    private void SetVisible(DashboardCardRow row, bool visible) =>
        Save(DashboardCards.SetVisible(_cards, row.Id, visible));

    private void Move(DashboardCardRow row, int offset)
    {
        Save(DashboardCards.Move(_cards, row.Id, offset));
        var from = Rows.IndexOf(row);
        var to = _cards.First(c => c.Id == row.Id).Order;
        if (from >= 0 && from != to)
            Rows.Move(from, to);
        UpdateMoveButtons();
    }

    private void CycleSize(DashboardCardRow row)
    {
        Save(DashboardCards.CycleSize(_cards, row.Id));
        row.SizeText = _cards.First(c => c.Id == row.Id).Size.ToString();
    }

    private void Save(IReadOnlyList<DashboardCard> cards)
    {
        _cards = cards;
        DashboardCardSettings.Save(cards);
    }

    private void UpdateMoveButtons()
    {
        for (var i = 0; i < Rows.Count; i++)
            Rows[i].SetPosition(i == 0, i == Rows.Count - 1);
    }
}

public sealed partial class DashboardCardRow : ObservableObject
{
    private readonly Action<DashboardCardRow, bool> _setVisible;
    private bool _isFirst;
    private bool _isLast;

    [ObservableProperty]
    private bool _isVisible;

    [ObservableProperty]
    private string _sizeText;

    public DashboardCardRow(
        DashboardCard card,
        Action<DashboardCardRow, bool> setVisible,
        Action<DashboardCardRow, int> move,
        Action<DashboardCardRow> cycleSize)
    {
        _setVisible = setVisible;
        Id = card.Id;
        Title = DashboardCards.Title(card.Id);
        _isVisible = card.Visible;
        _sizeText = card.Size.ToString();
        MoveUpCommand = new RelayCommand(() => move(this, -1), () => !_isFirst);
        MoveDownCommand = new RelayCommand(() => move(this, 1), () => !_isLast);
        CycleSizeCommand = new RelayCommand(() => cycleSize(this));
    }

    public string Id { get; }

    public string Title { get; }

    public RelayCommand MoveUpCommand { get; }

    public RelayCommand MoveDownCommand { get; }

    public RelayCommand CycleSizeCommand { get; }

    partial void OnIsVisibleChanged(bool value) => _setVisible(this, value);

    public void SetPosition(bool isFirst, bool isLast)
    {
        _isFirst = isFirst;
        _isLast = isLast;
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
}
