using System.Windows;

namespace WinImeNext.Settings
{
    public partial class ConfirmationDialog : Window
    {
        public ConfirmationDialog(string title, string message, string confirmText)
        {
            InitializeComponent();
            TitleText.Text = title;
            MessageText.Text = message;
            ConfirmButton.Content = confirmText;
            Loaded += (_, _) =>
            {
                CancelButton.Focus();
            };
        }

        public static bool Confirm(
            Window owner,
            string title,
            string message,
            string confirmText)
        {
            var dialog = new ConfirmationDialog(title, message, confirmText)
            {
                Owner = owner
            };
            return dialog.ShowDialog() == true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
