using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class RoleMovementTuning : MonoBehaviourPunCallbacks
{
    [System.Serializable]
    public class MovementConfig
    {
        public float accelMultiplier = 1.0f;
        public float strafeMultiplier = 1.0f;
        public float verticalMultiplier = 1.0f;
        public float pitchMultiplier = 1.0f;
        public float turnMultiplier = 1.0f;
        public float rollMultiplier = 1.0f;
        public float maxSpeedMultiplier = 1.0f;
    }

    public ShipMovement movement;
    public MovementConfig interceptor = new()
    {
        accelMultiplier = 1.15f,
        strafeMultiplier = 1.1f,
        verticalMultiplier = 1.1f,
        pitchMultiplier = 1.2f,
        turnMultiplier = 1.2f,
        rollMultiplier = 1.2f,
        maxSpeedMultiplier = 1.1f
    };
    public MovementConfig guardian = new()
    {
        accelMultiplier = 0.85f,
        strafeMultiplier = 0.9f,
        verticalMultiplier = 0.9f,
        pitchMultiplier = 0.8f,
        turnMultiplier = 0.85f,
        rollMultiplier = 0.85f,
        maxSpeedMultiplier = 0.9f
    };

    float baseAccel;
    float baseStrafe;
    float baseVertical;
    float basePitch;
    float baseTurn;
    float baseRoll;
    float baseMaxSpeed;

    void Awake()
    {
        if (movement == null)
            movement = GetComponent<ShipMovement>();

        if (movement != null)
        {
            baseAccel = movement.accel;
            baseStrafe = movement.strafeAccel;
            baseVertical = movement.verticalAccel;
            basePitch = movement.pitchTorque;
            baseTurn = movement.turnTorque;
            baseRoll = movement.rollTorque;
            baseMaxSpeed = movement.maxSpeed;
        }
    }

    void Start()
    {
        ApplyRole(NetRoleUtility.GetRole(photonView.Owner));
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (targetPlayer != photonView.Owner || changedProps == null || !changedProps.ContainsKey(NetKeys.ROLE))
            return;

        ApplyRole(NetRoleUtility.GetRole(targetPlayer));
    }

    void ApplyRole(string roleCode)
    {
        if (movement == null)
            return;

        MovementConfig config = roleCode == NetRoles.Guardian ? guardian : interceptor;
        movement.accel = baseAccel * config.accelMultiplier;
        movement.strafeAccel = baseStrafe * config.strafeMultiplier;
        movement.verticalAccel = baseVertical * config.verticalMultiplier;
        movement.pitchTorque = basePitch * config.pitchMultiplier;
        movement.turnTorque = baseTurn * config.turnMultiplier;
        movement.rollTorque = baseRoll * config.rollMultiplier;
        movement.maxSpeed = baseMaxSpeed * config.maxSpeedMultiplier;
    }
}
