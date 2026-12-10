using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Frontend_interfaz_Multimodal_HMI.Models;
using Frontend_interfaz_Multimodal_HMI.Services;

namespace Frontend_interfaz_Multimodal_HMI.ViewModels;

public partial class MenuViewModel : ObservableRecipient,
    IRecipient<CatalogChangedMessage>,
    IRecipient<VoiceSelectDrinkMessage>,
    IRecipient<VoiceShowIngredientsMessage>,
    IRecipient<VoiceCloseIngredientsMessage>
{
    // La bebida del modal se CONSERVA al cerrar, para que el contenido siga
    // visible mientras dura la animación de salida.
    [ObservableProperty]
    private DrinkCardViewModel? _infoDrink;

    [ObservableProperty]
    private bool _isInfoOpen;

    private readonly IImageLoader _images;
    public ObservableCollection<DrinkCardViewModel> Items { get; } = new();
    private readonly OrderSession _order;
    private readonly INavigationService _nav;
    private string? _catalogSignature;

    public MenuViewModel(CatalogStore store, IImageLoader images, OrderSession order, INavigationService nav)
    {
        _images = images;
        _order = order;
        _nav = nav;
        Load(store.Items);
        IsActive = true;
    }

    public void Receive(CatalogChangedMessage message)
        => Application.Current?.Dispatcher.InvokeAsync(() => Load(message.Snapshot.Catalogo.Items));

    private void Load(IEnumerable<CobotMenuItem> items)
    {
        var list = items.ToList();

        // Si el catálogo llega igual que antes, no se reconstruyen las tarjetas
        // (así no se repite la animación de entrada sin necesidad).
        var signature = string.Join("|",
            list.Select(i => $"{i.NombreItem}~{i.PrecioItem}~{i.Ingredientes}~{i.Imagen}"));
        if (signature == _catalogSignature) { return; }
        _catalogSignature = signature;

        var openName = IsInfoOpen ? InfoDrink?.Name : null;

        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(new DrinkCardViewModel(item, _images));
        }

        if (openName is not null)
        {
            var match = FindDrink(openName);
            if (match is null) { IsInfoOpen = false; }
            else { InfoDrink = match; }
        }
    }

    [RelayCommand]
    private void ShowIngredients(DrinkCardViewModel? drink)
    {
        if (drink is null) { return; }
        InfoDrink = drink;
        IsInfoOpen = true;
    }

    [RelayCommand]
    private void CloseIngredients() => IsInfoOpen = false;

    private DrinkCardViewModel? FindDrink(string name)
        => Items.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

    [RelayCommand]
    private void SelectDrink(DrinkCardViewModel? drink)
    {
        if (drink is not null)
        {
            Choose(drink, StateSource.Touch, null);
        }
    }

    private void Choose(DrinkCardViewModel drink, StateSource source, string? orderId)
    {
        _order.Select(drink.Item);
        _nav.NavigateTo(Screen.Payment, source, orderId);
    }

    public void Receive(VoiceSelectDrinkMessage message)
    {
        var drink = FindDrink(message.DrinkName);
        if (drink is null)
        {
            Debug.WriteLine($"[Voz] Bebida no encontrada en el menú: {message.DrinkName}");
            return;
        }
        IsInfoOpen = false;
        Choose(drink, StateSource.Backend, message.OrderId);
    }

    public void Receive(VoiceShowIngredientsMessage message)
    {
        var drink = FindDrink(message.DrinkName);
        if (drink is { HasIngredients: true })
        {
            InfoDrink = drink;
            IsInfoOpen = true;
        }
    }

    public void Receive(VoiceCloseIngredientsMessage message) => IsInfoOpen = false;
}
