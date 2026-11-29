
using System;
using TMPro;
using UnityEngine;

public class CertificateDateUI : MonoBehaviour
{
    public TMP_Text dateText;

    void Start()
    {
        dateText.text = DateTime.Now.ToString("MMMM dd, yyyy");
    }
}
