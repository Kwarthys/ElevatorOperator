using Godot;
using System.Collections.Generic;

public partial class ElevatorDisplayer : Node2D
{
    [Export] private ColorRect elevatorBackground;
    private Color defaultBackgroundColor;
    [Export] private Color brokenBackgroundColor = new(1.0f, 0.0f, 0.0f);
    [Export] private AnimatedSprite2D elevatorAnimation;
    [Export] private Sprite2D targetModel;
    [Export] private Color restSelectionColor;
    [Export] private Color activeSelectionColor;
    [Export] private Color brokenSelectionColor;
    [Export] private float sizeScreenRatio = 0.15f;
    [Export] private float signAnimationDuration = 1.0f;
    [Export] private AudioStream buttonSound;
    [Export] public CruiseSoundManager cruiseSoundManager;
    [Export] private PackedScene brokenElevatorFXScene;
    private AudioStreamPlayer2D soundPlayer;
    private List<RichTextLabel> floorSigns = [];
    private List<float> animationTimers = [];

    private Texture2D elevatorTexture;

    public int soundScaleIndex = 0;

    public float horizontalRatio = 0.5f;

    [Export] private int sparkMaxAmount = 3;
    private List<BrokenElevatorSparksController> m_sparksControllers = [];

    public override void _Ready()
    {
        Position = Vector2.Zero; // make sure nothing is offset
        elevatorTexture = elevatorAnimation.SpriteFrames.GetFrameTexture("doors", 0);

        elevatorBackground.Size = elevatorTexture.GetSize();
        defaultBackgroundColor = elevatorBackground.Color;
        UpdateFloorSelectionDisplay(0);

        soundPlayer = ScaleGenerator.GeneratePlayerForPitchedSound(buttonSound, soundScaleIndex, "FX");
        AddChild(soundPlayer);

        cruiseSoundManager.Init(soundScaleIndex);

        for(int i = 0; i < 6; ++i)
        {
            RichTextLabel sign = Utils.GenerateTextLabel(i.ToString(), restSelectionColor, 60);
            AddChild(sign);
            floorSigns.Add(sign);
            sign.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            sign.Scale = new(0.5f, 0.5f);
            sign.PivotOffset = sign.Size * 0.5f;

            animationTimers.Add(-1.0f);
        }

        for(int i = 0; i < sparkMaxAmount; ++i)
        {
            var fx = brokenElevatorFXScene.Instantiate<BrokenElevatorSparksController>();
            AddChild(fx);
            m_sparksControllers.Add(fx);

            fx.Stop();
        }
    }

    public void UpdateDisplayPos(float pos, float targetPos)
    {
        elevatorAnimation.Position = DisplayUtils.ComputeScreenPosFromPos(new(horizontalRatio, pos));
        targetModel.Position = DisplayUtils.ComputeScreenPosFromPos(new(horizontalRatio, targetPos));

        elevatorBackground.Position = elevatorAnimation.Position - elevatorBackground.Size * 0.5f * elevatorBackground.Scale;
    }

    public void UpdateScale()
    {
        float targetSize = sizeScreenRatio * DisplayUtils.screenSize.Y;
        float scaler = targetSize / elevatorTexture.GetHeight();

        Vector2 reducedScale = new(scaler * 0.9f, scaler * 0.9f);

        elevatorAnimation.Scale = new(scaler, scaler);
        elevatorBackground.Scale = reducedScale;
        targetModel.Scale = reducedScale;
    }

    public void UpdateSigns(double dt)
    {
        float availableXSpace = elevatorTexture.GetWidth() * elevatorAnimation.Scale.X * 1.3f;
        float padding = 0.05f * availableXSpace;
        float signBaseSize = availableXSpace / 5.0f - padding;
        float startXPoint = availableXSpace * 0.5f;

        for(int i = 0; i < floorSigns.Count; ++i)
        {
            RichTextLabel sign = floorSigns[i];
            sign.Position = elevatorAnimation.Position - sign.Size * 0.5f;
            sign.Position -= new Vector2(startXPoint - i * (padding + signBaseSize), elevatorTexture.GetHeight() * elevatorAnimation.Scale.Y * 0.7f);

            float baseScale = signBaseSize / sign.Size.X;
            sign.Scale = new(baseScale, baseScale);

            if(animationTimers[i] > 0.0f)
            {
                sign.Scale *= 1.0f + 4.0f * animationTimers[i] * animationTimers[i] * animationTimers[i] * animationTimers[i];
                sign.Rotation = 1.2f * animationTimers[i] * animationTimers[i] * Mathf.Sin(animationTimers[i] * 2.0f * Mathf.Tau / signAnimationDuration);

                if(i % 2 == 0)
                    sign.Rotation *= -1.0f; // Reverse every other sign animation orientation for variety

                animationTimers[i] -= (float)dt;

                if(animationTimers[i] <= 0.0f)
                {
                    sign.Scale = new(baseScale, baseScale);
                    sign.Rotation = 0.0f;
                }
            }
        }
    }

    public void UpdateDoorDisplay(float status)
    {
        if(status < 0.05f)
            elevatorAnimation.Frame = 0;
        else if(status < 0.5f)
            elevatorAnimation.Frame = 1;
        else if(status < 0.95f)
            elevatorAnimation.Frame = 2;
        else
            elevatorAnimation.Frame = 3;
    }

    public void AnimateFloorSelection(int floor)
    {
        animationTimers[floor] = signAnimationDuration;
        soundPlayer?.Play();
    }

    public void UpdateFloorSelectionDisplay(int selectionFlags, double brokenAmount = 0.0)
    {
        int brokenSigns = brokenAmount < Mathf.Epsilon ? 0 : Mathf.CeilToInt(brokenAmount * floorSigns.Count);

        for(int i = 0; i < floorSigns.Count; ++i)
        {
            bool selected = (selectionFlags & (1 << i)) != 0;
            bool broken = (floorSigns.Count - brokenSigns) < i + 1;
            floorSigns[i].Clear();
            floorSigns[i].PushColor(broken ? brokenSelectionColor : selected ? activeSelectionColor : restSelectionColor);
            floorSigns[i].AddText(i.ToString());
            floorSigns[i].Pop();
        }

        elevatorBackground.Color = brokenAmount > 0.0f ? brokenBackgroundColor : defaultBackgroundColor;

    }

    public void Break()
    {
        float elevatorHalfSize = 0.5f * sizeScreenRatio * DisplayUtils.screenSize.Y;
        Vector2 elevatorPos = elevatorAnimation.Position;

        for(int i = 0; i < m_sparksControllers.Count; ++i)
        {
            m_sparksControllers[i].QueueRandStart(i * 0.3f);
            float xOffset = elevatorHalfSize * (GD.Randf() * 2.0f - 1.0f);
            float yOffset = elevatorHalfSize * (GD.Randf() * 2.0f - 1.0f);
            m_sparksControllers[i].Position = elevatorPos + new Vector2(xOffset, yOffset);
            m_sparksControllers[i].Rotation = GD.Randf() * Mathf.Tau;
        }
    }

    public void UpdateFX(double brokenAmount)
    {
        for(int i = 0; i < m_sparksControllers.Count; ++i)
        {
            double sparkThreshold = 0.5 * (m_sparksControllers.Count - i) / m_sparksControllers.Count;

            if(brokenAmount > sparkThreshold)
                return;

            m_sparksControllers[i].Stop();
        }
    }
}
