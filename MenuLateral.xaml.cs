using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace Esp32Medication;

public partial class MenuLateral : ContentPage
{
    private string _currentSelectedItem = "Home";
    private bool _isAnimating = false;

    // Cores profissionais
    private readonly Color _primaryBlue = Color.FromArgb("#2196F3");
    private readonly Color _iconInactive = Color.FromArgb("#475569");
    private readonly Color _textInactive = Color.FromArgb("#475569");
    private readonly Color _iconActive = Color.FromArgb("#2196F3");
    private readonly Color _textActive = Color.FromArgb("#2196F3");
    private readonly Color _dangerRed = Color.FromArgb("#EF4444");

    public MenuLateral()
    {
        InitializeComponent();

        // Inicializar com Home selecionado (sem animação)
        SetItemSelected("Home");
    }

    private async void OnMenuItemTapped(object sender, TappedEventArgs e)
    {
        if (_isAnimating) return; // Evita múltiplos toques durante animação

        if (e.Parameter is string item && item != _currentSelectedItem)
        {
            _isAnimating = true;

            // Desselecionar item atual (RÁPIDO - 50ms)
            await SetItemDeselected(_currentSelectedItem);

            // Selecionar novo item (RÁPIDO - 50ms)
            await SetItemSelectedAsync(item);

            _currentSelectedItem = item;
            _isAnimating = false;
        }
    }

    private async Task SetItemSelectedAsync(string item)
    {
        switch (item)
        {
            case "Home":
                await AnimateSelection(HomeBackground, HomeBar, HomeIcon, HomeLabel, true);
                break;
            case "Alarmes":
                await AnimateSelection(AlarmesBackground, AlarmesBar, AlarmesIcon, AlarmesLabel, true);
                break;
            case "NovoAlarme":
                await AnimateSelection(NovoAlarmeBackground, NovoAlarmeBar, NovoAlarmeIcon, NovoAlarmeLabel, true);
                break;
            case "Sobre":
                await AnimateSelection(SobreBackground, SobreBar, SobreIcon, SobreLabel, true);
                break;
            case "Config":
                await AnimateSelection(ConfigBackground, ConfigBar, ConfigIcon, ConfigLabel, true);
                break;
            case "Conexao":
                await AnimateSelection(ConexaoBackground, ConexaoBar, ConexaoIcon, ConexaoLabel, true);
                break;
        }
    }

    private async Task SetItemDeselected(string item)
    {
        switch (item)
        {
            case "Home":
                await AnimateSelection(HomeBackground, HomeBar, HomeIcon, HomeLabel, false);
                break;
            case "Alarmes":
                await AnimateSelection(AlarmesBackground, AlarmesBar, AlarmesIcon, AlarmesLabel, false);
                break;
            case "NovoAlarme":
                await AnimateSelection(NovoAlarmeBackground, NovoAlarmeBar, NovoAlarmeIcon, NovoAlarmeLabel, false);
                break;
            case "Sobre":
                await AnimateSelection(SobreBackground, SobreBar, SobreIcon, SobreLabel, false);
                break;
            case "Config":
                await AnimateSelection(ConfigBackground, ConfigBar, ConfigIcon, ConfigLabel, false);
                break;
            case "Conexao":
                await AnimateSelection(ConexaoBackground, ConexaoBar, ConexaoIcon, ConexaoLabel, false);
                break;
        }
    }

    private async Task AnimateSelection(Border background, Border bar, Image icon, Label label, bool selected)
    {
        if (selected)
        {
            // Fundo com gradiente suave
            background.Opacity = 1;
            await background.FadeTo(0.8, 50);

            // Barra lateral
            bar.WidthRequest = 4;
            await bar.FadeTo(1, 30);

            // Mudar cores do ícone e texto para azul
            var fontImageSource = (FontImageSource)icon.Source;
            fontImageSource.Color = _iconActive;
            icon.Source = fontImageSource;

            label.TextColor = _textActive;
        }
        else
        {
            // Remover fundo
            background.Opacity = 0;

            // Remover barra lateral
            bar.WidthRequest = 0;
            bar.Opacity = 0;

            // Restaurar cores originais
            var fontImageSource = (FontImageSource)icon.Source;
            fontImageSource.Color = _iconInactive;
            icon.Source = fontImageSource;

            label.TextColor = _textInactive;
        }

        await Task.CompletedTask;
    }

    private void SetItemSelected(string item)
    {
        // Versão sem animação para inicialização
        switch (item)
        {
            case "Home":
                HomeBackground.Opacity = 0.8;
                HomeBar.WidthRequest = 4;
                HomeBar.Opacity = 1;

                var homeIconSource = (FontImageSource)HomeIcon.Source;
                homeIconSource.Color = _iconActive;
                HomeIcon.Source = homeIconSource;

                HomeLabel.TextColor = _textActive;
                break;

            case "Alarmes":
                AlarmesBackground.Opacity = 0.8;
                AlarmesBar.WidthRequest = 4;
                AlarmesBar.Opacity = 1;

                var alarmesIconSource = (FontImageSource)AlarmesIcon.Source;
                alarmesIconSource.Color = _iconActive;
                AlarmesIcon.Source = alarmesIconSource;

                AlarmesLabel.TextColor = _textActive;
                break;

            case "NovoAlarme":
                NovoAlarmeBackground.Opacity = 0.8;
                NovoAlarmeBar.WidthRequest = 4;
                NovoAlarmeBar.Opacity = 1;

                var novoAlarmeIconSource = (FontImageSource)NovoAlarmeIcon.Source;
                novoAlarmeIconSource.Color = _iconActive;
                NovoAlarmeIcon.Source = novoAlarmeIconSource;

                NovoAlarmeLabel.TextColor = _textActive;
                break;

            case "Sobre":
                SobreBackground.Opacity = 0.8;
                SobreBar.WidthRequest = 4;
                SobreBar.Opacity = 1;

                var sobreIconSource = (FontImageSource)SobreIcon.Source;
                sobreIconSource.Color = _iconActive;
                SobreIcon.Source = sobreIconSource;

                SobreLabel.TextColor = _textActive;
                break;

            case "Config":
                ConfigBackground.Opacity = 0.8;
                ConfigBar.WidthRequest = 4;
                ConfigBar.Opacity = 1;

                var configIconSource = (FontImageSource)ConfigIcon.Source;
                configIconSource.Color = _iconActive;
                ConfigIcon.Source = configIconSource;

                ConfigLabel.TextColor = _textActive;
                break;

            case "Conexao":
                ConexaoBackground.Opacity = 0.8;
                ConexaoBar.WidthRequest = 4;
                ConexaoBar.Opacity = 1;

                var conexaoIconSource = (FontImageSource)ConexaoIcon.Source;
                conexaoIconSource.Color = _iconActive;
                ConexaoIcon.Source = conexaoIconSource;

                ConexaoLabel.TextColor = _textActive;
                break;
        }
    }

    private async void OnLogoutTapped(object sender, TappedEventArgs e)
    {
        bool confirm = await DisplayAlert("Sair", "Deseja realmente sair?", "Sim", "Não");
        if (confirm)
        {
            // Animação rápida de fade out
            await this.FadeTo(0, 100);
            Application.Current.MainPage = new NavigationPage(new MainPage());
        }
    }

    // Método para navegação (pode ser chamado de outras páginas)
    public void NavigateTo(string page)
    {
        if (page != _currentSelectedItem)
        {
            SetItemDeselected(_currentSelectedItem).Wait();
            SetItemSelectedAsync(page).Wait();
            _currentSelectedItem = page;
        }
    }
}