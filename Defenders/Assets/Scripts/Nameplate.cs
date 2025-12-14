using Photon.Pun;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class Nameplate : MonoBehaviour
{
    [Tooltip("UI component (TMP_Text or Text) used to display the player's nickname.")]
    public Component nameText;
    [Tooltip("If true, the nameplate will constantly face the player's camera.")]
    public bool faceCamera = true;

    PhotonView pv;
    Transform cameraTransform;
    PropertyInfo textProperty;

    void Awake()
    {
        pv = GetComponentInParent<PhotonView>();
        EnsureTextBinding();
    }

    void OnValidate()
    {
        EnsureTextBinding();
    }

    void OnEnable()
    {
        UpdateCameraReference();
        UpdateDisplayName();
    }

    void LateUpdate()
    {
        if (!faceCamera)
            return;

        if (cameraTransform == null || !cameraTransform.gameObject.activeInHierarchy)
            UpdateCameraReference();

        if (cameraTransform != null)
            transform.forward = cameraTransform.forward;
    }

    void EnsureTextBinding()
    {
        if (nameText == null)
            nameText = FindPreferredTextComponent();

        if (nameText != null)
            textProperty = nameText.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
    }

    Component FindPreferredTextComponent()
    {
        var tmpType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro");
        if (tmpType != null)
        {
            var tmpComponent = GetComponentInChildren(tmpType);
            if (tmpComponent != null)
                return tmpComponent;
        }

        return GetComponentInChildren<Text>();
    }

    void UpdateCameraReference()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            return;
        }

        if (Camera.allCamerasCount > 0)
        {
            var cameras = Camera.allCameras;
            if (cameras != null && cameras.Length > 0)
                cameraTransform = cameras[0].transform;
        }
    }

    void UpdateDisplayName()
    {
        if (textProperty == null || nameText == null)
            return;

        string nickname = pv != null && pv.Owner != null && !string.IsNullOrEmpty(pv.Owner.NickName)
            ? pv.Owner.NickName
            : "Player";
        textProperty.SetValue(nameText, nickname, null);
    }
}
