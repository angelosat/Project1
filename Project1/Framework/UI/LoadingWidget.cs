using Microsoft.Xna.Framework;
using Project1.Framework.Helpers;
using Project1.Framework.UI;
using Project1.Framework.UI.Primitives;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Project1.Core.UI
{
    class LoadingWidget : GroupBox, IDisposable
    {
        readonly LabelNew LblLoading, LblInfo;
        readonly Panel PanelBar;
        readonly BarImmediate ProgressBar;
        readonly ProgressFloat MapLoadProgress;
        public Action Callback = () => { };
        IDisposable ProgressSubscription;
        LoadingProgress Progress;
        void UpdateProgress()
        {
            this.LblInfo.Text = this.Progress.CurrentTask;
            //Debug.WriteLine($"[LOAD] Widget updated label: {this.LblInfo.Text}");
            //Debug.WriteLine($"[LOAD] Widget {System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this.LblInfo)}: {this.LblInfo.Text}");
            this.MapLoadProgress.Percentage = this.Progress.Percentage;
        }

        public void Dispose()
        {
            this.ProgressSubscription?.Dispose();
        }
        public LoadingWidget(int barWidth, LoadingProgress progress) : this(barWidth)
        {
            this.Progress = progress;
            this.ProgressSubscription = progress.Subscribe(this.UpdateProgress);
            this.UpdateProgress();
        }
        public LoadingWidget(int barWidth)
        {
            this.MapLoadProgress = new ProgressFloat();
            this.PanelBar = new Panel() { AutoSize = true };
            this.ProgressBar = new BarImmediate(this.MapLoadProgress) { Width = barWidth };
            this.PanelBar.Controls.Add(this.ProgressBar);
            this.PanelBar.LocationFunc = () => new Vector2((float)Math.Floor( this.LblInfo.BottomCenter.X), (float)Math.Floor(this.LblInfo.BottomCenter.Y));
            this.PanelBar.Anchor = new Vector2(.5f, 0);
            this.LblLoading = new LabelNew("Please wait...")
            {
                LocationFunc = () => new Vector2((int)(this.PanelBar.Width * 0.5f), 0),
                Anchor = Vector2.UnitX * 0.5f
            };
            this.LblInfo = new LabelNew() { AutoSize = true };
            this.LblInfo.LocationFunc = () => this.LblLoading.BottomCenter;
            this.LblInfo.Anchor = new Vector2(.5f, 0);
            this.Controls.Add(this.LblLoading, this.LblInfo, this.PanelBar);
            this.AutoSize = true;
        }
        public LoadingWidget(int barWidth, string initialMessage, float initialPercentage)
        {
            this.MapLoadProgress = new ProgressFloat() { Percentage = initialPercentage };
            this.LblLoading = new LabelNew("Please wait...") { Location = new Vector2((int)(barWidth * 0.5f), 0) };
            this.LblLoading.Anchor = Vector2.UnitX * 0.5f;
            this.LblInfo = new LabelNew(initialMessage);
            this.PanelBar = new Panel() { AutoSize = true };
            this.ProgressBar = new BarImmediate(this.MapLoadProgress) { Width = barWidth };
            this.PanelBar.Controls.Add(this.ProgressBar);
            this.PanelBar.Location = new Vector2(0, this.LblInfo.Bottom);
            this.LblInfo.Location = new Vector2(this.PanelBar.Location.X + this.PanelBar.Width / 2, this.PanelBar.Location.Y);
            this.LblInfo.Anchor = new Vector2(0.5f, 1);
            this.Controls.Add(this.LblInfo, this.PanelBar);
        }
        public void Refresh(string text, float percentage)
        {
            this.LblInfo.Text = text;
            this.MapLoadProgress.Percentage = percentage;
            if (percentage < 1)
                return;
            this.Callback();
        }
    }
}
