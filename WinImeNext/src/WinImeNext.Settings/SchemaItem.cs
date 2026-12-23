using System.Windows;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    internal sealed class SchemaItem : INotifyPropertyChanged
    {
        public SchemaItem(RimeSchemaDefinition schema, bool isCurrent)
        {
            Id = schema.Id;
            Name = schema.Name;
            Group = schema.Group;
            Description = string.IsNullOrWhiteSpace(schema.Description)
                ? "Rime 输入方案"
                : schema.Description;
            IsCurrent = isCurrent;
        }

        public string Id { get; }
        public string Name { get; }
        public string Group { get; }
        public string Description { get; }
        public bool IsCurrent { get; private set; }
        public Visibility CurrentVisibility => IsCurrent ? Visibility.Visible : Visibility.Collapsed;

        public void RefreshCurrent(bool isCurrent)
        {
            IsCurrent = isCurrent;
            OnPropertyChanged(nameof(CurrentVisibility));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
