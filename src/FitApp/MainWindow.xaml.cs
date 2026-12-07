using System.Windows;
using FitApp.Services;
using FitApp.Views;

namespace FitApp;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        FlowDirection = Loc.Flow;
        Navigator.Host = Host;
        Navigator.Go(new WelcomeView());
    }
}
