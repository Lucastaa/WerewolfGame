using Firebase;
using Firebase.Database;
using Firebase.Extensions;
using System;
using System.Collections.Generic;
using UnityEngine;

public class FirebaseInit : MonoBehaviour
{
    DatabaseReference dbReference;
    void Awake()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                var options = new AppOptions
                {
                    ApiKey = FirebaseApp.DefaultInstance.Options.ApiKey,
                    AppId = FirebaseApp.DefaultInstance.Options.AppId,
                    ProjectId = FirebaseApp.DefaultInstance.Options.ProjectId,
                    StorageBucket = FirebaseApp.DefaultInstance.Options.StorageBucket,
                    DatabaseUrl = new System.Uri("https://werewolfgame4player-default-rtdb.asia-southeast1.firebasedatabase.app/")
                };

                FirebaseApp app = FirebaseApp.Create(options, "CustomApp");

                FirebaseDatabase database = FirebaseDatabase.GetInstance(app);
                DatabaseReference dbRef = database.RootReference;

                Debug.Log("Firebase custom app initialized with correct URL.");
            }
            else
            {
                UnityEngine.Debug.LogError("Could not resolve Firebase dependencies.");
            }
        });
    }
    public void Start()
    {
        dbReference = FirebaseDatabase.DefaultInstance.RootReference;
        // Create data using a Dictionary<string, object>
        // Include ServerValue.Timestamp directly as the value
        var messageData = new Dictionary<string, object>
        {
            { "sender", "Unity Game" },
            { "content", "Hello from my Firebase GameObject!" },
            { "timestamp", ServerValue.Timestamp } // Pass the ServerValue.Timestamp object directly
        };

        string messageKey = DateTime.Now.ToString("yyyyMMddHHmmssfff"); // Use a timestamp as a unique key

        // Use SetValueAsync with the Dictionary
        dbReference.Child("gameMessages").Child(messageKey).SetValueAsync(messageData).ContinueWith(task => {
            if (task.IsFaulted)
            {
                // Handle the error...
                Debug.LogError("Failed to send message to Firebase: " + task.Exception);
            }
            else if (task.IsCompleted)
            {
                Debug.Log("Message successfully sent to Firebase!");
                // You can optionally get the snapshot of the sent data if needed
                // DataSnapshot snapshot = task.Result;
            }
        });
        Debug.Log("Got Realtime Database root reference!");
    }
}

