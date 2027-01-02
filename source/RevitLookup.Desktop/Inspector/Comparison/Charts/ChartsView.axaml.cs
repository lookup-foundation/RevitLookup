// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using RevitLookup.Desktop.Inspector.Steps;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Represents the charts of a <see cref="ComparisonStep" />.
/// </summary>
internal sealed partial class ChartsView : UserControl
{
    /// <summary>
    ///     Identifies the <see cref="ColumnCount" /> property.
    /// </summary>
    public static readonly DirectProperty<ChartsView, int> ColumnCountProperty = AvaloniaProperty.RegisterDirect<ChartsView, int>(nameof(ColumnCount), view => view.ColumnCount);

    /// <summary>
    ///     The height of a card in the skeleton.
    /// </summary>
    public const double PendingCardHeight = 256;

    /// <summary>
    ///     The smallest width of a card with a neighbor.
    /// </summary>
    private const double MinCardWidth = 400;

    private ComparisonStep? _step;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ChartsView" /> class.
    /// </summary>
    public ChartsView()
    {
        InitializeComponent();
        Lines.AddHandler(Button.ClickEvent, OnTitleClick);
    }

    /// <summary>
    ///     Gets or sets the open object with the pane of the details.
    /// </summary>
    [GeneratedStyledProperty]
    public partial InspectorViewModel? Inspector { get; set; }

    /// <summary>
    ///     Gets the number of the cards side by side.
    /// </summary>
    public int ColumnCount { get; private set => SetAndRaise(ColumnCountProperty, ref field, value); } = 1;

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        if (_step is not null)
        {
            _step.Charts.ScrollOffset = Scroll.Offset.Y;
            _step.PropertyChanged -= OnStepPropertyChanged;
        }

        _step = DataContext as ComparisonStep;
        ShowCards();
        if (_step is null)
        {
            return;
        }

        _step.PropertyChanged += OnStepPropertyChanged;

        Scroll.UpdateLayout();
        Scroll.Offset = new Vector(0, _step.Charts.ScrollOffset);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != BoundsProperty)
        {
            return;
        }

        var columnCount = Math.Max(1, (int)(Bounds.Width / MinCardWidth));
        if (ColumnCount != columnCount)
        {
            ColumnCount = columnCount;
            ShowCards();
        }

        UpdatePendingCards();
    }

    private void UpdatePendingCards()
    {
        var cardCount = ColumnCount * (int)Math.Ceiling(Bounds.Height / PendingCardHeight);

        while (PendingCards.ItemCount < cardCount)
        {
            PendingCards.Items.Add(PendingCards.ItemCount);
        }

        while (PendingCards.ItemCount > cardCount)
        {
            PendingCards.Items.RemoveAt(PendingCards.ItemCount - 1);
        }
    }

    private void ShowCards()
    {
        UpdateVisibility();
        Lines.ItemsSource = _step?.Rows.OfType<ChartCard>().Chunk(ColumnCount).Select(cards => new ChartLine { Cards = cards, ColumnCount = ColumnCount }).ToArray();
    }

    private void UpdateVisibility()
    {
        this.ShowBars(_step, PendingCards);
        Cards.IsVisible = _step is { IsPending: false, Rows.Count: > 0 };
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ComparisonStep.Rows):
                ShowCards();
                break;
            case nameof(ComparisonStep.IsPending):
                UpdateVisibility();
                break;
        }
    }

    private void OnTitleClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source is Button { DataContext: ChartCard })
        {
            Inspector?.Details.IsVisibleInWideWindow = true;
        }
    }
}
