using Godot;
using System;

public partial class BrokenElevatorSparksController : Node2D
{
    [Export] private GpuParticles2D particleSystem;

    private double m_dtCounter = 0.0;
    private double m_startTimer = -1.0;

    public void Start() { if(particleSystem.Emitting == false) particleSystem.Emitting = true; }
    public void Stop() { if(particleSystem.Emitting) particleSystem.Emitting = false; }
    public void QueueRandStart(float timer) { m_startTimer = timer; }

    public override void _Process(double dt)
    {
        if(m_startTimer < 0.0)
            return;

        m_dtCounter += dt;

        if(m_dtCounter > m_startTimer)
        {
            m_startTimer = -1.0;
            m_dtCounter = 0.0;
            Start();
        }
    }
}
