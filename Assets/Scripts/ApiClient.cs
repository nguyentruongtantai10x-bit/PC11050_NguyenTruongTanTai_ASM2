using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class ApiClient : MonoBehaviour
{
    [SerializeField] private string baseUrl = "http://localhost:5080";

    private string token;

    public bool HasToken { get { return !string.IsNullOrEmpty(token); } }

    public void SetToken(string newToken)
    {
        token = newToken;
    }

    public void ClearToken()
    {
        token = null;
    }

    public void Send(string method, string path, string body, Action<string, long> callback)
    {
        StartCoroutine(SendRoutine(method, path, body, callback));
    }

    private IEnumerator SendRoutine(string method, string path, string body, Action<string, long> callback)
    {
        string url = baseUrl + path;
        using (UnityWebRequest request = method == "GET"
            ? UnityWebRequest.Get(url)
            : UnityWebRequest.Post(url, body ?? "{}", "application/json"))
        {
            if (HasToken)
            {
                request.SetRequestHeader("Authorization", "Bearer " + token);
            }
            request.timeout = 10;

            yield return request.SendWebRequest();

            long statusCode = (long)request.responseCode;
            string responseText = request.downloadHandler != null ? request.downloadHandler.text : "";

            if (request.result == UnityWebRequest.Result.Success)
            {
                if (callback != null) callback(responseText, statusCode);
                yield break;
            }

            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                if (callback != null)
                {
                    callback("Không kết nối được máy chủ API. Hãy kiểm tra BE đã chạy chưa.", -1);
                }
                yield break;
            }

            string message = ExtractMessage(responseText);
            if (string.IsNullOrEmpty(message))
            {
                message = "Lỗi " + statusCode;
            }
            if (callback != null) callback(message, statusCode);
        }
    }

    private static string ExtractMessage(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            ErrorDto error = JsonUtility.FromJson<ErrorDto>(json);
            return error != null ? error.message : null;
        }
        catch
        {
            return null;
        }
    }
}
