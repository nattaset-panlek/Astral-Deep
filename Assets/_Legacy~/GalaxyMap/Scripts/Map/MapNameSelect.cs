using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class MapNameSelect : MonoBehaviour
{
    Text name_ = null;
    public MapControl mapControl;
    public Vector3 positionOnMap_;
    public Vector3 Offsets;

    private void Start()
    {
        name_ = GetComponent<Text>();
    }

    void Update()
    {
        name_.text = mapControl.MapSelect_;

        if (transform != null)
        {
            Vector3 screenPosition = mapControl.camera_.WorldToScreenPoint(positionOnMap_);
            transform.position = screenPosition + Offsets;
        }

        if(!mapControl._read_map._MapOpen)
        {
            positionOnMap_ = new Vector3(0,0,0);
        }

        if(mapControl._read_map._MapOpen && mapControl.MapSelect_ != "")
        {
            positionOnMap_ = GameObject.Find(mapControl.MapSelect_).transform.position;
        }
    }
}
