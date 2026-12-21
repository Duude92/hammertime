using Avalonia.Controls;
using UI.Shell;
using UI.BspEditor.Tools;
using Sledge.BspEditor.Tools;
using Avalonia.Threading;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Tools.Vertex.Tools;
using Sledge.Common.Easings;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Translations;
using System;
using System.ComponentModel.Composition;
using Sledge.Shell;
using Avalonia.Interactivity;
using UI.Common;
using Sledge.BspEditor.Tools.Vertex.Tools.Controls;

namespace UI.BspEditor.Tools;

[Export(typeof(IVertexPointControl))]

[AutoTranslate]
public partial class VertexPointControl : AvaloniaControl, IVertexPointControl, IVertexSubControl
{
    public bool AutomaticallyMerge
    {
        get => AutoMerge.IsChecked.Value;
        set => AutoMerge.IsChecked = value;
    }

    public bool SplitEnabled
    {
        get => SplitButton.IsEnabled;
        set => SplitButton.IsEnabled = value;
    }

    #region Translations

    public string MergeOverlappingVertices { set => this.InvokeLater(() => MergeButton.Content = value); }
    public string MergeAutomatically { set => this.InvokeLater(() => AutoMerge.Content = value); }
    public string SplitFace { set => this.InvokeLater(() => SplitButton.Content = value); }
    public string ShowPoints { set => this.InvokeLater(() => ShowPointsCheckbox.Content = value); }
    public string ShowMidpoints { set => this.InvokeLater(() => ShowMidpointsCheckbox.Content = value); }
    public string MergeResults { get; set; }

    #endregion

    private const int FadeTimeMs = 1000;
    private readonly DispatcherTimer _fadeTimer;
    private readonly Easing _fadeEasing;
    private long _fadeLastTick;
    private long _fadeRemaining;

    public VertexPointControl()
    {
        InitializeComponent();
        MergeResultsLabel.Content = "";
        MergeResultsLabel.Opacity = 0;
        _fadeEasing = Easing.FromType(EasingType.Sinusoidal, EasingDirection.Out);
        _fadeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _fadeTimer.Tick += (_, _) => UpdateFade();
    }
    public void InvokeLater(Action action) => this.Invoke(() => action());

    private void StartFade()
    {
        _fadeRemaining = FadeTimeMs;
        _fadeLastTick = System.Environment.TickCount64;
        MergeResultsLabel.Opacity = 1;
        _fadeTimer.Start();
    }

    private void UpdateFade()
    {
        var now = System.Environment.TickCount64;
        _fadeRemaining -= (now - _fadeLastTick);
        _fadeLastTick = now;
        if (_fadeRemaining <= 0)
        {
            _fadeTimer.Stop();
            MergeResultsLabel.Opacity = 0;
            return;
        }
        var val = _fadeEasing.Evaluate(_fadeRemaining / (double)FadeTimeMs);
        MergeResultsLabel.Opacity = Math.Clamp(val, 0, 1);
    }

    private void SplitButtonClicked(object sender, RoutedEventArgs e)
    {
        Oy.Publish("Command:Run", new CommandMessage("BspEditor:VertexSplitEdge"));
    }

    private void MergeButtonClicked(object sender, RoutedEventArgs e)
    {
        Oy.Publish("VertexPointTool:Merge", string.Empty);
    }

    public void ShowMergeResult(int mergedVertices, int removedFaces)
    {
        if (mergedVertices + removedFaces <= 0) return;
        this.InvokeLater(() =>
        {
            MergeResultsLabel.Content = String.Format(MergeResults ?? "Merged {0} vertices, removed {1} faces", mergedVertices, removedFaces);
            StartFade();
        });
    }

    private void ShowPointsChanged(object sender, RoutedEventArgs e)
    {
        VertexPointTool.VisiblePoints v;
        var sp = ShowPointsCheckbox.IsChecked.Value;
        var smp = ShowMidpointsCheckbox.IsChecked.Value;

        if (sp && smp)
        {
            v = VertexPointTool.VisiblePoints.All;
        }
        else if (sp)
        {
            v = VertexPointTool.VisiblePoints.Vertices;
        }
        else if (smp)
        {
            v = VertexPointTool.VisiblePoints.Midpoints;
        }
        else if (sender == ShowMidpointsCheckbox)
        {
            v = VertexPointTool.VisiblePoints.Vertices;
            ShowPointsCheckbox.IsChecked = true;
        }
        else
        {
            v = VertexPointTool.VisiblePoints.Midpoints;
            ShowMidpointsCheckbox.IsChecked = true;
        }

        Oy.Publish("VertexPointTool:SetVisiblePoints", v.ToString());
    }

    public void SetVisiblePoints(VertexPointTool.VisiblePoints visiblePoints)
    {
        ShowPointsCheckbox.IsChecked = visiblePoints != VertexPointTool.VisiblePoints.Midpoints;
        ShowMidpointsCheckbox.IsChecked = visiblePoints != VertexPointTool.VisiblePoints.Vertices;
    }
}
