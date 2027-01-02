using Project1.Core.UI;
using Project1.Framework.UI;
using System;

namespace Project1.Core.Systems.Crafting;

internal sealed class CraftingOrder_Gui : GroupBox
{
    readonly CraftingOrder Order;
    readonly LabelNew LabelAmount;
    readonly ComboBoxFinalFinal<CraftMode> ModeCBox;
    CraftMode _modePredicted;
    int _amountPredicted;
    readonly ButtonFinal btnDetails;
    readonly IconButton btnClose;
    public CraftingOrder_Gui(CraftingOrder order, int availableWidth)
    {
        this.AutoSize = false;
        this.Width = availableWidth;
        this.Height = BackgroundStyle.ButtonMedium.Left.Height * 2;

        order.Workstation.Map.Events.ListenTo<CraftOrderUpdatedEvent>(onCraftOrderModified);

        this.Order = order;
        this._modePredicted = order.Mode;
        this._amountPredicted = order.TargetAmount;

        this.BackgroundColor = UIManager.DefaultListItemBackgroundColor;
        this.MouseThrough = false;

        var orderName = new LabelNew(order.Source.GetLabel());// { Location = btnUp.TopRight };
        this.ModeCBox = new ComboBoxFinalFinal<CraftMode>(CraftingOrder.AllModes, this._modePredicted, this.Width / 2, c => c.ToString())
        {
            AnchorNew = Anchors.Bottom | Anchors.Left
        };
        this.ModeCBox.SelectionChanged += (source, e) => this.ChangeFinishMode(e.SelectedItem);
    
        this.btnClose = new IconButton(Icon.X)
        {
            BackgroundTexture = UIManager.Icon16Background,
            LeftClickAction = RemoveOrder,
            Anchor = new(1, 0),
            LocationFunc = () => this.TopRightLocal,
        };
        btnClose.ShowOnParentFocus(true);

        //var btnMinus = new ButtonFinal("-", Minus, Button.DefaultHeight);
        //var btnPlus = new ButtonFinal("+", Plus, Button.DefaultHeight);
        var btnMinus = new IconButton('-', Minus) { BackgroundTexture = UIManager.Icon16Background, };
        var btnPlus = new IconButton('+', Plus) { BackgroundTexture = UIManager.Icon16Background, };
        //this.LabelAmount = new LabelNew(() => this._amountPredicted.ToString()) { Width = 20 };
        this.LabelAmount = new LabelNew(() => this.GetCraftModeLabel(order)) { Width = 20 };
        var amounts = new GroupBox();
        //amounts.AddControlsHorizontally(orderName, btnMinus, btnPlus, this.LabelAmount, this.ModeCBox);

        this.btnDetails = new ButtonFinal("Details", ToggleDetails, this.Width / 2);
       
        //this.AddControlsVertically(amounts, btnDetails);

        this.AddControlsVertically(
            new GroupBox().AddControlsHorizontally(orderName, btnMinus, btnPlus, this.LabelAmount),
            new GroupBox().AddControlsHorizontally(this.ModeCBox, this.btnDetails)
            );
        this.AddControls(btnClose);
        this.InvalidateOn(order.Notifier);
    }
    private string GetCraftModeLabel(CraftingOrder order)
    {
        return order.Mode switch
        {
            CraftMode.StockpileLimit => $"{order.CurrentAmount}/{this._amountPredicted}",
            CraftMode.FixedAmount => $"{this._amountPredicted}x",
            CraftMode.Infinite => string.Empty,
            _ => throw new ArgumentOutOfRangeException()
        };
    }
    //public CraftingOrder_Gui(CraftingOrder order)
    //{
    //    order.Workstation.Map.Events.ListenTo<CraftOrderUpdatedEvent>(onCraftOrderModified);

    //    this.Order = order;
    //    this._modePredicted = order.Mode;
    //    this._amountPredicted = order.Amount;

    //    this.BackgroundColor = UIManager.DefaultListItemBackgroundColor;
    //    this.MouseThrough = false;

    //    //var orderName = new Label(order.LabelReadable);// { Location = btnUp.TopRight };
    //    var orderName = new LabelNew(order.Source.GetLabel());// { Location = btnUp.TopRight };
    //    this.ModeCBox = new ComboBoxNewNew<CraftingOrder.CraftMode>(CraftingOrder.AllModes, 100, c => c.ToString(), ChangeFinishMode, () => this._modePredicted)
    //    {
    //        AnchorNew = Anchors.Bottom | Anchors.Left
    //    };

    //    this.AddControls(orderName
    //        ,
    //        this.ModeCBox
    //        );
    //    var width = 0;// 290;
    //    this.btnClose = new IconButton(Icon.X)
    //    {
    //        BackgroundTexture = UIManager.Icon16Background,
    //        LeftClickAction = RemoveOrder
    //    };
    //    btnClose.ShowOnParentFocus(true);
    //    btnClose.AnchorNew = Anchors.Right | Anchors.Top;
    //    this.AddControls(btnClose);

    //    var btnMinus = new ButtonFinal("-", Minus, Button.DefaultHeight);// { Location = this.ModeCBox.TopRight };
    //    //{
    //    //    MaximumSize = new(Button.DefaultHeight, Button.DefaultHeight)
    //    //};
    //    var btnPlus = new ButtonFinal("+", Plus, Button.DefaultHeight);// { Location = btnMinus.TopRight };
    //    //{
    //    //    MaximumSize = new(Button.DefaultHeight, Button.DefaultHeight)
    //    //};
    //    this.LabelAmount = new LabelNew(() => this._amountPredicted.ToString()) { Location = btnPlus.TopRight };

    //    this.AddControls(btnMinus, btnPlus, this.LabelAmount);

    //    this.btnDetails = new Button("Details", ToggleDetails);
    //    this.btnDetails.AnchorNew = Anchors.Bottom | Anchors.Right;
    //    this.AddControls(btnDetails);

    //}
    void ToggleDetails()
    {
        var win = new OrderSettingsGuiDetails(this.Order).ToWindow("Filters");
        win.ToggleSmart();
    }
    //public override void OnLayout(int availableWidth, int availableHeight)
    //{
    //    this.Width = availableWidth;
    //    this.Height = availableHeight;
    //    base.OnLayout(availableWidth, availableHeight);
    //}

    private void onCraftOrderModified(CraftOrderUpdatedEvent e)
    {
        if (this.Order == e.Order)
        {
            this._modePredicted = e.Order.Mode;
            this._amountPredicted = e.Order.TargetAmount;
        }
    }

    void MoveDown()
    {
        Packets_Crafting.SendPlayerModifiedOrder(this.Order.Workstation.Parent.Map, this.Order, 1, 0, this.Order.Mode);
    }
    void MoveUp()
    {
        Packets_Crafting.SendPlayerModifiedOrder(this.Order.Workstation.Parent.Map, this.Order, -1, 0, this.Order.Mode);
    }
    void ChangeOrderPriority(bool p)
    {
    }
    void RemoveOrder()
    {
        Packets_Crafting.SendPlayerDeletedOrder(this.Order.Workstation.Parent.Map, this.Order);
    }
    void Minus()
    {
        this._amountPredicted--;
        Packets_Crafting.SendPlayerModifiedOrder(this.Order.Workstation.Parent.Map, this.Order, 0, -1, this.Order.Mode);
    }
    void Plus()
    {
        this._amountPredicted++;
        Packets_Crafting.SendPlayerModifiedOrder(this.Order.Workstation.Parent.Map, this.Order, 0, 1, this.Order.Mode);
    }
    void ChangeFinishMode(CraftMode mode)
    {
        this._modePredicted = mode;
        Packets_Crafting.SendPlayerModifiedOrder(this.Order.Workstation.Parent.Map, this.Order, 0, 0, mode);
    }
}
