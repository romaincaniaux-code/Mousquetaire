using System.Windows;

namespace Mousquetaire.Services;

public sealed class WpfNotificationService(Window owner) : INotificationService
{
    public void ShowInformation(string title, string message)
    {
        new NotificationWindow(owner, title, message).ShowDialog();
    }
}
