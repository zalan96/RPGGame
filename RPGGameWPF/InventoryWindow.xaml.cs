using RPGGameWPF.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RPGGameWPF
{
    /// <summary>
    /// Interaction logic for InventoryWindow.xaml
    /// </summary>
    public partial class InventoryWindow : Window
    {
        private readonly Hero _hero;
        private readonly Action _onChanged;
        private readonly Action<Item>? _onDropToGround;

        public InventoryWindow(Hero hero, Action onChanged, Action<Item>? onDropToGround)
        {
            InitializeComponent();
            _hero = hero;
            _onChanged = onChanged;
            _onDropToGround = onDropToGround;

            Refresh();
        }

        private void Refresh()
        {
            ItemsList.Items.Clear();
            foreach (var it in _hero.Inventory.Items)
                ItemsList.Items.Add(it);

            var eq = _hero.Inventory.Equipment;
            string w = eq.Weapon == null ? "-" : eq.Weapon.ToString();
            string a = eq.Armor == null ? "-" : eq.Armor.ToString();

            StatsText.Text =
                $"HP: {_hero.Hp}/{_hero.MaxHp}\n" +
                $"ATK: {_hero.AttackTotal}\n" +
                $"DEF: {_hero.DefenseTotal}\n\n" +
                $"Weapon:\n{w}\n\nArmor:\n{a}";
        }

        private Item? SelectedItem()
        {
            return ItemsList.SelectedItem as Item;
        }

        private void UseButton_Click(object sender, RoutedEventArgs e)
        {
            var it = SelectedItem();
            if (it == null) return;

            if (it is not PotionItem potion)
            {
                MessageBox.Show("Ez nem potion.");
                return;
            }

            int before = _hero.Hp;
            _hero.Hp = Math.Min(_hero.MaxHp, _hero.Hp + potion.HealAmount);
            _hero.Inventory.RemoveItem(it);

            MessageBox.Show($"Heal: {before} -> {_hero.Hp}");
            _onChanged();
            Refresh();
        }

        private void EquipButton_Click(object sender, RoutedEventArgs e)
        {
            var it = SelectedItem();
            if (it == null) return;

            if (it is WeaponItem || it is ArmorItem)
            {
                _hero.Inventory.Equipment.Equip(it);
                _onChanged();
                Refresh();
                return;
            }

            MessageBox.Show("Csak fegyver vagy páncél equipelhető.");
        }

        private void DropButton_Click(object sender, RoutedEventArgs e)
        {
            var it = SelectedItem();
            if (it == null) return;

            _hero.Inventory.RemoveItem(it);
            _onDropToGround?.Invoke(it);
            _onChanged();
            Refresh();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}