using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Authentication;
using System.Threading.Tasks;
using System;


public static class BackendInit
{    
    
    public static async Task<bool> InitializeAsync(string env)
    {
        Environment = env;   // remembered even when this start is offline, so a later retry uses the same environment

        try
        {
            if(UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                if (env == "production")
                {
                    options.SetEnvironmentName("production");

                }
                else if(env == "development")
                {
                    options.SetEnvironmentName("development");
                }
                else
                {
                    GameLog.LogError("Invalid environment");
                    IsOnline = false;
                    return false;
                }
                await UnityServices.InitializeAsync(options);
            }
            if(!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            GameLog.Log($"Player {AuthenticationService.Instance.PlayerId}");
            IsOnline = true;
            return true;
        }
        catch (Exception e)
        {
            GameLog.LogWarning("Error: " + e.Message);
            IsOnline = false;
            return false;
        } 
    }

    public static bool IsOnline { get; private set;}
    public static string Environment { get; private set; } = "development";
    public static string PlayerId
    {
        get
        {
            if (IsOnline && AuthenticationService.Instance.IsSignedIn)
            {
                return AuthenticationService.Instance.PlayerId;
            }
            else
            {
                return "no ID";
            }
        }
    }
}
