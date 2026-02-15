using ChatLLM.Maui.ViewModels;
using ChatLLM.Maui.Models;
using System.Collections.Specialized;
using System.Linq;

namespace ChatLLM.Maui.Views;

public partial class ChatPage : ContentPage
{
    private ChatViewModel _viewModel;

    public ChatPage(ChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;

        // Auto-scroll logic
        _viewModel.Messages.CollectionChanged += OnMessagesChanged;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_viewModel.Messages.Count > 0)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(100);
                // Asegurarse de que el CollectionView tiene nombre en XAML (MessagesCollectionView)
                MessagesCollectionView.ScrollTo(_viewModel.Messages.Last(), position: ScrollToPosition.End, animate: true);
            });
        }
    }
}
