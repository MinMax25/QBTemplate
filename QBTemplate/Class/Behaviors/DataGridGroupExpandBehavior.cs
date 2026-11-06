using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;

namespace QBTemplate.Class.Behaviors
{
    public class DataGridGroupExpandBehavior : Behavior<DataGrid>
    {
        #region Properties

        #region StyledProperty

        // 全てのグループを展開するかどうか
        public static readonly StyledProperty<bool> IsExpandedProperty =
            AvaloniaProperty.Register<DataGridGroupExpandBehavior, bool>(nameof(IsExpanded));

        #endregion

        public bool IsExpanded
        {
            get => GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        #endregion

        #region Methods

        #region Property Change Handler

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == IsExpandedProperty)
            {
                UpdateExpanders(change.GetNewValue<bool>());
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

            var groups = AssociatedObject.CollectionView?.Groups;
            if (groups == null)
            {
                return;
            }

            foreach (var group in groups.OfType<DataGridCollectionViewGroup>())
            {
                if (isExpanded)
                {
                    AssociatedObject.ExpandRowGroup(group, true);
                }
                else
                {
                    AssociatedObject.CollapseRowGroup(group, true);
                }
            }
        }

        #endregion

        #endregion
    }
}
