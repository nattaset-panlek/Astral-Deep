using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class planet : MonoBehaviour
{

    public enum axits_
    {
        X, 
        Y, 
        Z
    };

    public enum isPlanet
    {
        Yes,
        No
    };

    public axits_ axits = axits_.Y;
    public isPlanet isPlanet_ = isPlanet.No;
    public float rotationSpeed = 5f;


    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.transform.position = new Vector3(0,0,0);
        }
    }

    private void Start()
    {
        if(isPlanet_ == isPlanet.Yes)
        {
            string randomFourLetterString = GetRandomFourLetterString();
            gameObject.name = $"{randomFourLetterString}-{GetRandomNumber()}{GetRandomNumber()}{GetRandomNumber()}";
        }
    }

    float newYRotation;
    Quaternion newRotation;


    void LateUpdate()
    {
        Quaternion currentRotation = transform.rotation;


        switch (axits)
        {

            case axits_.X:

                newYRotation = currentRotation.eulerAngles.x + rotationSpeed * Time.deltaTime;
                newRotation = Quaternion.Euler(newYRotation, currentRotation.eulerAngles.y, currentRotation.eulerAngles.z);
                transform.rotation = newRotation;

                break;
                case axits_.Y:

                 newYRotation = currentRotation.eulerAngles.y + rotationSpeed * Time.deltaTime;
                 newRotation = Quaternion.Euler(currentRotation.eulerAngles.x, newYRotation, currentRotation.eulerAngles.z);
                transform.rotation = newRotation;

                break;
                case axits_.Z:

                 newYRotation = currentRotation.eulerAngles.z + rotationSpeed * Time.deltaTime;
                 newRotation = Quaternion.Euler(currentRotation.eulerAngles.x, currentRotation.eulerAngles.y, newYRotation);
                transform.rotation = newRotation;

                break;
                default:
                break;


        }

    }

    public static int GetRandomNumber()
    {
        System.Random random = new System.Random();
        return random.Next(10);
    }
    public static string GetRandomFourLetterString()
    {
        System.Random random = new System.Random();
        char[] letters = new char[4];

        for (int i = 0; i < 4; i++)
        {
            int asciiValue = random.Next((int)'A', (int)'Z' + 1);
            char randomLetter = (char)asciiValue;
            letters[i] = randomLetter;
        }

        return new string(letters);
    }

}
