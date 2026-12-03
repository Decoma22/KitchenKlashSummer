using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] public float offset = 5f;
    [SerializeField] public float offset2 = -7f;
    private Func<Vector3> GetCameraFollowPositionFunc;
    
    public void Setup(Func<Vector3> GetCameraFollowPositionFunc)
    {
        this.GetCameraFollowPositionFunc = GetCameraFollowPositionFunc;
    }
    
    // Update is called once per frame
    void Update()
    {
        Vector3 cameraFollowPosition = GetCameraFollowPositionFunc();
        //  cameraFollowPosition.z = transform.position.z;
        cameraFollowPosition.y += offset;
        cameraFollowPosition.z += offset2;
        transform.position = cameraFollowPosition;
    }
}
