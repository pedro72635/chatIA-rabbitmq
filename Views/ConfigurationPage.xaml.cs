using ChatLLM.Maui.ViewModels;

namespace ChatLLM.Maui.Views;

public partial class ConfigurationPage : ContentPage
{
    public ConfigurationPage(ConfigurationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
