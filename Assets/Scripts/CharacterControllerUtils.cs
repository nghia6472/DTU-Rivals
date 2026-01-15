using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class CharacterControllerUtils
{
    // Hàm này chỉ tính toán vector, không ảnh hưởng đến mạng nên giữ nguyên logic
    public static Vector3 GetNormalWithSphereCast(CharacterController characterController, LayerMask layerMask = default)
    {
        Vector3 normal = Vector3.up;
        Vector3 center = characterController.transform.position + characterController.center;
        
        // Tính khoảng cách cast xuống dưới chân
        float distance = characterController.height / 2f + characterController.stepOffset + 0.01f;

        RaycastHit hit;
        
        // Bắn cầu (SphereCast) xuống để tìm bề mặt tiếp xúc
        if (Physics.SphereCast(center, characterController.radius, Vector3.down, out hit, distance, layerMask))
        {
            normal = hit.normal;
        }

        return normal;
    }
}