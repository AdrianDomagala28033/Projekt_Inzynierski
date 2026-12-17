using Godot;
using System;

public partial class PlayerInformation : Control
{
    [Export] public TextureProgressBar healthBar;
    [Export] public Label backpackCapacity;
    
    public void InitializeInterface()
    {
        healthBar.MaxValue = Player.localPlayer.maxHealth;
        backpackCapacity.Text = $"{Player.localPlayer.backpack.SumItems()}/{Player.localPlayer.backpack.maxBackpackCapacity}";
        healthBar.Value = Player.localPlayer.CurrentHealth;

        Player.localPlayer.backpack.OnItemsQuantityChanged += UpdateItemsCounter;
        Player.localPlayer.OnHealthChanged += UpdateHealthBar;
    }

    private void UpdateHealthBar(int currentHealth)
    {
        healthBar.Value = currentHealth;
    }


    public void UpdateItemsCounter()
    {
        backpackCapacity.Text = $"{Player.localPlayer.backpack.SumItems()}/{Player.localPlayer.backpack.maxBackpackCapacity}";
    }

}
