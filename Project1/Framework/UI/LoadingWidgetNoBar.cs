using Microsoft.Xna.Framework;
using Project1.Framework.UI;
using System;

namespace Project1.Core.UI;

class LoadingWidgetNoBar : GroupBox
{
    public Action Callback = () => { };

    public override void Draw(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
    {
        base.Draw(sb);
    }
    public override void Draw(Microsoft.Xna.Framework.Graphics.SpriteBatch sb, Rectangle viewport)
    {
        base.Draw(sb, viewport);
    }
}
