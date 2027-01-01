using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Project1.Core.Input;
using Project1.Core.Blocks;
using Project1.Core.Screens;
using Project1.Core.Towns;
using Project1.Core.AI;
using Project1.Core.Graphics;
using Project1.Core.UI.Settings;
using Project1.Core.Networking;
using Project1.Core.Simulation;
using Project1.Core.Entities;
using Project1.Core.Animations;
using Project1.Framework.UI;
using Project1.Framework;
using Project1.Core.Systems.Presentation;
using Project1.Core.Rendering;
using System.Runtime.InteropServices;

namespace Project1.Core;

/// <summary>
/// This is the main type for your game
/// </summary>
public class Game1 : Game
{
    [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode devMode);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }
    const int FpsDisplayRefreshRate = 0;
    internal int GetDisplayRefreshRate()
    {
        var form = (System.Windows.Forms.Form)
            System.Windows.Forms.Control.FromHandle(this.Window.Handle);

        var screen = System.Windows.Forms.Screen.FromControl(form);

        var mode = new DevMode
        {
            dmDeviceName = string.Empty,
            dmFormName = string.Empty,
            dmSize = (short)Marshal.SizeOf<DevMode>()
        };

        if (EnumDisplaySettings(screen.DeviceName, -1, ref mode) &&
            mode.dmDisplayFrequency > 1)
            return mode.dmDisplayFrequency;

        return 60;
    }
    public GraphicsDeviceManager graphics;
    public SpriteBatch spriteBatch;
    public SpriteBatch UIspriteBatch;
    public Effect Effect;
    public GameScreen CurrentRoom;
    public Random Random;
    public static Game1 Instance;
    public static TextInputHandler Input;
    double FpsTimer;
    int Fps;
    public static Renderer Renderer;// = new();
    internal LoadingTaskRunner? LoadingTasks;

    static public Rectangle Bounds => new(0, 0, Instance.graphics.PreferredBackBufferWidth, Instance.graphics.PreferredBackBufferHeight);

    public List<GameSystem> GameComponents = new();
    public Network Network;

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        Server.Stop();
        base.OnExiting(sender, args);
    }

    public Game1()
    {

        Instance = this;
        graphics = new GraphicsDeviceManager(this)
        {
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferHalfPixelOffset = true
        };
        Content.RootDirectory = "Content";
        IsFixedTimeStep = false;
        graphics.SynchronizeWithVerticalRetrace = false;
        graphics.PreparingDeviceSettings += new EventHandler<PreparingDeviceSettingsEventArgs>(graphics_PreparingDeviceSettings);
        graphics.DeviceReset += new EventHandler<EventArgs>(graphics_DeviceReset);
        graphics.DeviceResetting += new EventHandler<EventArgs>(graphics_DeviceResetting);
        //graphics.DeviceCreated += new EventHandler<EventArgs>(graphics_DeviceCreated);
        Window.AllowUserResizing = false;// true;
        Window.ClientSizeChanged += new EventHandler<EventArgs>(Window_ClientSizeChanged);
        this.IsMouseVisible = true;
      
        // put these here to prevent thousands of framerate in the menus resulting in gpu whine noise
        this.IsFixedTimeStep = true;
        //this.TargetElapsedTime = TimeSpan.FromSeconds(1d / 120d);

    }
    internal void ApplyMaxFps(int maxFps)
    {
        int displayRefreshRate = this.GetDisplayRefreshRate();

        int targetFps = maxFps == FpsDisplayRefreshRate
            ? displayRefreshRate
            : Math.Min(maxFps, displayRefreshRate);

        this.IsFixedTimeStep = true;
        this.TargetElapsedTime = TimeSpan.FromSeconds(1d / targetFps);
    }
    void Window_ClientSizeChanged(object sender, EventArgs e)
    {
        //var displayMode = Instance.graphics.GraphicsDevice.Adapter.SupportedDisplayModes[SurfaceFormat.Color].First();
        //graphics.PreferredBackBufferWidth = displayMode.Width;// Math.Max(displayMode.Width, Instance.Window.ClientBounds.Width);
        //graphics.PreferredBackBufferHeight = displayMode.Height;// Math.Max(displayMode.Height, Instance.Window.ClientBounds.Height);
        //graphics.ApplyChanges();
        //Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Video").GetOrCreateElement("Resolution").GetOrCreateElement("Width").Value = graphics.PreferredBackBufferWidth.ToString();
        //Engine.Config.GetOrCreateElement("Settings").GetOrCreateElement("Video").GetOrCreateElement("Resolution").GetOrCreateElement("Height").Value = graphics.PreferredBackBufferHeight.ToString();
        //Engine.Config.Save("config.xml");
    }

    //void graphics_DeviceCreated(object sender, EventArgs e)
    //{
    //    this.ApplyVideoSettings();
    //}
    internal void ApplyVideoSettings()
    {
        this.ApplyVideoSettings(
            VideoSettings.CurrentWindowMode,
            VideoSettings.CurrentResolution);
    }
    internal void ApplyVideoSettings(WindowMode mode, Point resolution)
    {
        int width = resolution.X;
        int height = resolution.Y;
        //var mode = VideoSettings.CurrentWindowMode;

        //int width = VideoSettings.CurrentResolution.X;
        //int height = VideoSettings.CurrentResolution.Y;


        var form = (System.Windows.Forms.Form)
            System.Windows.Forms.Control.FromHandle(this.Window.Handle);

        var screen = System.Windows.Forms.Screen.FromControl(form);

        form.WindowState = System.Windows.Forms.FormWindowState.Normal;

        this.graphics.IsFullScreen = mode == WindowMode.Fullscreen;

        if (mode == WindowMode.Windowed)
        {
            form.FormBorderStyle =
                System.Windows.Forms.FormBorderStyle.FixedSingle;
        }
        else
        {
            form.FormBorderStyle =
                System.Windows.Forms.FormBorderStyle.None;

            width = screen.Bounds.Width;
            height = screen.Bounds.Height;
        }

        this.graphics.PreferredBackBufferWidth = width;
        this.graphics.PreferredBackBufferHeight = height;

        Client.Instance.MainView?.Resize(width, height);
        Server.Instance.MainView?.Resize(width, height);

        this.graphics.ApplyChanges();

        switch (mode)
        {
            case WindowMode.Windowed:
                {
                    form.ClientSize = new System.Drawing.Size(width, height);

                    var workingArea = screen.WorkingArea;

                    form.Location = new System.Drawing.Point(
                        workingArea.Left + (workingArea.Width - form.Width) / 2,
                        workingArea.Top + (workingArea.Height - form.Height) / 2);

                    break;
                }

            case WindowMode.BorderlessFullscreen:
                form.Bounds = screen.Bounds;
                break;
        }
    }
    //internal void ApplyVideoSettings()
    //{
    //    var resolution = Engine.Config.Descendants("Video").FirstOrDefault();
    //    graphics.PreferredBackBufferWidth = (int?)resolution.Element("Resolution").Element("Width") ?? graphics.PreferredBackBufferWidth;
    //    graphics.PreferredBackBufferHeight = (int?)resolution.Element("Resolution").Element("Height") ?? graphics.PreferredBackBufferHeight;
    //    graphics.IsFullScreen = (bool?)resolution.Element("Fullscreen") ?? true;
    //    ToggleBorderlessFullscreen();
    //    graphics.ApplyChanges();
    //}

    //public static void ToggleBorderlessFullscreen()
    //{
    //    System.Windows.Forms.Application.EnableVisualStyles();
    //    System.Windows.Forms.Form gameForm = (System.Windows.Forms.Form)System.Windows.Forms.Control.FromHandle(Game1.Instance.Window.Handle);
    //    if (Instance.GraphicsDevice.Adapter.CurrentDisplayMode is var mode && mode.Width == Instance.graphics.PreferredBackBufferWidth && mode.Height == Instance.graphics.PreferredBackBufferHeight)
    //        gameForm.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
    //    else
    //        gameForm.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
    //}

    void graphics_DeviceResetting(object sender, EventArgs e)
    {
        "resetting".ToConsole();
    }

    void graphics_DeviceReset(object sender, EventArgs e)
    {
        "reset".ToConsole();
    }

    void graphics_PreparingDeviceSettings(object sender, PreparingDeviceSettingsEventArgs e)
    {
        e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;
        "preparing".ToConsole();
    }
    
    /// <summary>
    /// Allows the game to perform any initialization it needs to before starting to run.
    /// This is where it can query for any required services and load any non-graphic
    /// related content.  Calling base.Initialize will enumerate through any components
    /// and initialize them as well.
    /// </summary>
    protected override void Initialize()
    {
        Engine.Init(this);
        this.ApplyMaxFps(VideoSettings.CurrentMaxFps);
        Input = new TextInputHandler(Window.Handle);
        ScreenManager.Initialize();
        Random = new Random();

        base.Initialize();
        Animation.Export();
        this.Network = new Network();
        //EnsureInitHelper.Init();
        GameSettings.Init();
        Renderer = new();

    }


    /// <summary>
    /// LoadContent will be called once per game and is the place to load
    /// all of your content.
    /// </summary>
    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(Game1.Instance.GraphicsDevice);
        UIManager.LoadContent();
        ScreenManager.LoadContent();
        //Effect = Game1.Instance.Content.Load<Effect>("Effect3");
        MapBase.Initialize();
        // TODO: use this.Content to load your game content here

        /// def init
        DefOfHelper.Init();
        EnsureInitHelper.Init();
        Def.ValidateAll();
        PresentationSystem.Init();

        GameObject.LoadTemplates();

        Sprite.Initialize(); // why did i put it before the previous call? i have to bake the sprite atlas after initializing item templates

        Block.Initialize();

        Reaction.Initialize();
      
        Cell.Initialize();

        this.GameComponents.Add(new GameManager());
        this.GameComponents.Add(new TownsManager());
        this.GameComponents.Add(new AIManager());

        foreach (var item in this.GameComponents)
            item.Initialize();



        // bake atlases
        // TODO put these in each respective initialize/loadcontent call above
        Sprite.Atlas.Bake();
        Block.Atlas.Bake();
        UIManager.Atlas.Initialize(this.GraphicsDevice);//.Bake();
    }

    /// <summary>
    /// UnloadContent will be called once per game and is the place to unload
    /// all content.
    /// </summary>
    protected override void UnloadContent()
    {
        // TODO: Unload any non ContentManager content here
    }

    readonly double UPDATE_INTERVAL = 1f / Ticks.PerSecond;
    double lastFrameTime = 0.0;
    double cyclesLeftOver = 0.0;
    /// <summary>
    /// Allows the game to run logic such as updating the world,
    /// checking for collisions, gathering input, and playing audio.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    protected override void Update(GameTime gameTime)
    {
        //if (DeviceReset)
        //{
        //    Sprite.Atlas.OnDeviceLost();
        //    Block.Atlas.OnDeviceLost();
        //    UIManager.Atlas.OnDeviceLost();
        //    DeviceReset = false;
        //}
      
        // fixed time step
        double currentTime, updateIterations;
        currentTime = gameTime.TotalGameTime.TotalSeconds;
        updateIterations = (currentTime - lastFrameTime + cyclesLeftOver);
        int updatesOccured = 0;
        
        while (updateIterations > UPDATE_INTERVAL)
        {
            updateIterations -= UPDATE_INTERVAL;
            // Allows the game to exit
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == Microsoft.Xna.Framework.Input.ButtonState.Pressed)
                this.Exit();

            // i put this inside the loop again because if it's outside it resets the mouseover faster than the camera has the chance to process it for mouseover in its update
            // if it's outside the loop, i had to do mousepicking in the camera draw method in order for it to work
            Controller.Instance.Update(); 

            this.Network.Update(gameTime);
            if (this.LoadingTasks?.Update() == true)
                this.LoadingTasks = null;
            ScreenManager.Instance.Update(this, gameTime);
          
            Log.Update();
            base.Update(gameTime);
            updatesOccured++;
        }
       
        cyclesLeftOver = updateIterations;
        lastFrameTime = currentTime;
    }
    
    /// <summary>
    /// This is called when the game should draw itself.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        ScreenManager.Instance.Draw(spriteBatch, Renderer);
        this.LoadingTasks?.OnDraw();
        Controller.Instance.MouseoverNext.Valid = true; // i added this here to fix mouseover flickering but it caused other problems
        base.Draw(gameTime);
        var elapsed = gameTime.ElapsedGameTime.TotalSeconds;
        this.FpsTimer += elapsed;
        if (this.FpsTimer > 1)
        {
            this.FpsTimer -= 1;
            this.Window.Title = "FPS: " + this.Fps.ToString();
            this.Fps = 0;
        }
        Fps++;
    }
}
