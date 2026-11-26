using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using libQBAvalonia.Behaviors;

namespace QBTemplate.Behaviors;

public class DataGridGroupExpandBehavior : Behavior<DataGrid>
{
    #region Properties

    #region StyledProperty

    public static readonly StyledProperty<GroupExpandRequest> RequestProperty =
        AvaloniaProperty.Register<DataGridGroupExpandBehavior, GroupExpandRequest>(nameof(Request));

    #endregion

    public GroupExpandRequest Request
    {
        get => GetValue(RequestProperty);
        set => SetValue(RequestProperty, value);
    }

    #endregion

    #region Methods

    #region Property Change Handler

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == RequestProperty && change.GetNewValue<GroupExpandRequest>() is GroupExpandRequest request)
        {
            UpdateExpanders(request.IsExpanded);
        }
    }

    #endregion

    #region General

    private void UpdateExpanders(bool isExpanded)
    {
        if (AssociatedObject == null)
        {
            return;
        }

        DataGridExtendBehavior.SetAllRowGroupsExpanded(AssociatedObject, isExpanded);
    }

    #endregion

    #endregion
}
