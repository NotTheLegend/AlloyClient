using System.Collections.Generic;
using System.Linq;
using AlloyClient.Game.Objects;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud.Inventory
{
    public sealed class TabStrip : Sprite
    {
        private enum TabTypes
        {
            None,
            Inventory,
            StatsView,
            Backpack,
            PetInfo
        }

        public static readonly Signal OnSwitchTab = new();
        public static readonly Signal<bool> OnQuickActions = new();

        public static bool IsBackpackOpen { get; private set; }

        private readonly uint TabColor = 2368034;
        private readonly uint BackgroundColor = 7039594;

        private readonly Dictionary<TabTypes, CutEdgeRect> _tabs = new();
        private readonly Dictionary<TabTypes, IconButton> _buttons = new();
        private TabTypes _selected;
        private readonly Sprite _tabRow;

        private readonly InventoryGrid _inventoryGrid;
        private readonly InventoryGrid _backpackPanel;
        private readonly StatsPanel _statsPanel;

        private readonly Player _owner;

        public TabStrip(Player owner)
        {
            _owner = owner;

            _tabRow = AddChild(new Sprite());
            AddTab(TabTypes.Inventory);
            AddTab(TabTypes.StatsView);

            _inventoryGrid = AddChild(new InventoryGrid(_owner, 4, false));
            AddPotionSlots(_inventoryGrid);

            _statsPanel = AddChild(new StatsPanel(_owner));

            _backpackPanel = AddChild(new InventoryGrid(_owner, 12, false, true));
            AddPotionSlots(_backpackPanel);

            OnTabSelected(TabTypes.Inventory);

            AddEventListener(Event.AddedToStage, () =>
            {
                OnSwitchTab.Add(SelectNext);
                OnQuickActions.Add(ShowQuickActions);
            });
            AddEventListener(Event.RemovedFromStage, () =>
            {
                OnSwitchTab.Remove(SelectNext);
                OnQuickActions.Remove(ShowQuickActions);
            });
        }

        public void Update()
        {
            if (_owner.HasBackPack && !_tabs.ContainsKey(TabTypes.Backpack))
            {
                AddTab(TabTypes.Backpack);
            }

            _inventoryGrid.Update();
            _backpackPanel.Update();
            _statsPanel.Update();
        }

        private void AddTab(TabTypes type)
        {
            int X = 6 + _tabs.Count * 40;
            int Y = -24;

            var tab = new CutEdgeRect(new CutEdgeConfig { Width = 34, Height = 24, CutX = 5, CutY = 5, Cuts = CutEdges.Top, Color = Color.RGB(BackgroundColor) });
            tab.X = X;
            tab.Y = Y;

            _tabRow.AddChild(tab);
            _tabs.Add(type, tab);

            _buttons[type] = _tabRow.AddChild(new IconButton(new IconButtonConfig
            {
                Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 23 + (int)type, false),
                Alpha = 1,
                X = X + 6,
                Y = Y,
                Width = 24,
                Height = 24,
                OnClick = () => OnTabSelected(type)
            }));
        }

        private void AddPotionSlots(InventoryGrid grid)
        {
            var slots = grid.AddChild(new PotionSlots(_owner));
            slots.X = 8;
            slots.Y = 114;
        }

        private void ShowQuickActions(bool isShown)
        {
            _inventoryGrid.ShowQuickActions(isShown);
            _backpackPanel.ShowQuickActions(isShown);
        }

        private void SelectNext()
        {
            var types = _tabs.Keys.ToList();
            var next = types[(types.IndexOf(_selected) + 1) % types.Count];
            OnTabSelected(next);

            if (Stage.Focus is ItemTile tile && (tile.Parent == _inventoryGrid || tile.Parent == _backpackPanel))
            {
                Stage.Focus = _buttons[next]; // the slot is hidden now
            }
        }

        private void OnTabSelected(TabTypes selected)
        {
            _selected = selected;
            IsBackpackOpen = selected == TabTypes.Backpack;

            foreach (var (type, tab) in _tabs)
            {
                tab.SetColor(Color.RGB(type == selected ? TabColor : BackgroundColor));
            }

            _inventoryGrid.Visible = selected == TabTypes.Inventory;
            _statsPanel.Visible = selected == TabTypes.StatsView;
            _backpackPanel.Visible = selected == TabTypes.Backpack;
        }
    }

    public class StatsPanel : Sprite
    {
        private const int ColumnWidth = 100;
        private const int ColumnGap = 8;
        private const int RowHeight = 24;

        private readonly Player _owner;
        private readonly Sprite _left;
        private readonly Sprite _right;

        private readonly StatView _attack;
        private readonly StatView _defense;
        private readonly StatView _speed;
        private readonly StatView _dexterity;
        private readonly StatView _vitality;
        private readonly StatView _wisdom;

        public StatsPanel(Player owner)
        {
            _owner = owner;

            var bg = new CutEdgeRect(new CutEdgeConfig { Width = InventoryGrid.BackgroundWidth, Height = InventoryGrid.BackgroundHeight, CutX = 6, CutY = 6, Cuts = CutEdges.All, Color = Color.RGB(0x242222) });
            AddChild(bg);

            _left = AddChild(new Sprite());
            _right = AddChild(new Sprite());
            _left.Y = _right.Y = InventoryGrid.BackgroundHeight / 2;

            _attack = AddStat("ATK", _left, 0);
            _speed = AddStat("SPD", _left, 1);
            _vitality = AddStat("VIT", _left, 2);

            _defense = AddStat("DEF", _right, 0, false);
            _dexterity = AddStat("DEX", _right, 1);
            _wisdom = AddStat("WIS", _right, 2);

            Update();
        }

        private static StatView AddStat(string name, Sprite column, int row, bool redOnZero = true)
        {
            var stat = column.AddChild(new StatView(name, redOnZero));
            stat.Y = (row - 1) * RowHeight;
            return stat;
        }

        public void Update()
        {
            var max = _owner.Properties.PlayerProperties;
            _attack.Update(_owner.Attack, _owner.AttackBoost, max.MaxAttack);
            _defense.Update(_owner.Defense, _owner.DefenseBoost, max.MaxDefense);
            _speed.Update(_owner.Speed, _owner.SpeedBoost, max.MaxSpeed);
            _dexterity.Update(_owner.Dexterity, _owner.DexterityBoost, max.MaxDexterity);
            _vitality.Update(_owner.Vitality, _owner.VitalityBoost, max.MaxVitality);
            _wisdom.Update(_owner.Wisdom, _owner.WisdomBoost, max.MaxWisdom);

            var columnWidth = Math.Max(ColumnWidth, _left.Width + ColumnGap);
            _left.X = (InventoryGrid.BackgroundWidth - columnWidth - _right.Width) / 2;
            _right.X = _left.X + columnWidth;
        }
    }
}
