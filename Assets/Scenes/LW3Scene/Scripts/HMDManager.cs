using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class HMDManager : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        if (XRSettings.isDeviceActive)
            Debug.Log("XR device name: " + XRSettings.loadedDeviceName);
        else
            Debug.Log("No XR device active");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
