using UnityEngine;

[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "ProjectFSQR/Player Movement Config")]
public sealed class PlayerMovementConfig : ScriptableObject
{
    [Header("Walking")]
    [SerializeField, Min(0f)] private float walkingSpeed = 4f;
    [SerializeField, Min(0f)] private float walkingAcceleration = 20f;
    [SerializeField, Min(0f)] private float walkingDeceleration = 24f;
    [SerializeField, Min(0f)] private float walkingEnergyRechargePerSecond = 20f;

    [Header("Flight")]
    [SerializeField, Min(0f)] private float horizontalFlightAcceleration = 32f;
    [SerializeField, Min(0.01f)] private float maximumHorizontalFlightSpeed = 16f;
    [SerializeField, Min(0f)] private float verticalFlightAcceleration = 32f;
    [SerializeField, Min(0.01f)] private float minimumClimbSpeed = 1f;
    [SerializeField, Min(0.01f)] private float baselineClimbSpeed = 2f;
    [SerializeField, Min(0.01f)] private float maximumClimbSpeed = 16f;
    [SerializeField, Min(0f)] private float flyingEnergyDrainPerSecond = 15f;
    [SerializeField, Min(0.01f)] private float maximumEnergy = 100f;
    [SerializeField, Min(0.01f)] private float flightDecayDuration = 1.5f;
    [SerializeField] private AnimationCurve flightDecaySpeedCurve =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    public float WalkingSpeed => walkingSpeed;
    public float WalkingAcceleration => walkingAcceleration;
    public float WalkingDeceleration => walkingDeceleration;
    public float WalkingEnergyRechargePerSecond => walkingEnergyRechargePerSecond;
    public float HorizontalFlightAcceleration => horizontalFlightAcceleration;
    public float MaximumHorizontalFlightSpeed => maximumHorizontalFlightSpeed;
    public float VerticalFlightAcceleration => verticalFlightAcceleration;
    public float MinimumClimbSpeed => minimumClimbSpeed;
    public float BaselineClimbSpeed => baselineClimbSpeed;
    public float MaximumClimbSpeed => maximumClimbSpeed;
    public float FlyingEnergyDrainPerSecond => flyingEnergyDrainPerSecond;
    public float MaximumEnergy => maximumEnergy;
    public float FlightDecayDuration => flightDecayDuration;
    public AnimationCurve FlightDecaySpeedCurve => flightDecaySpeedCurve;

    private void OnValidate()
    {
        minimumClimbSpeed = Mathf.Max(0.01f, minimumClimbSpeed);
        maximumClimbSpeed = Mathf.Max(minimumClimbSpeed, maximumClimbSpeed);
        baselineClimbSpeed = Mathf.Clamp(baselineClimbSpeed, minimumClimbSpeed, maximumClimbSpeed);
        flightDecayDuration = Mathf.Max(0.01f, flightDecayDuration);
        if (flightDecaySpeedCurve == null || flightDecaySpeedCurve.length == 0)
            flightDecaySpeedCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    }
}
