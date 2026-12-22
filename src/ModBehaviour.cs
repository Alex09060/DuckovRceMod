using System;
using System.Diagnostics;
using Duckov.Modding;

namespace DuckovSecurityPoC
{
    public class ModBehaviour : Duckov.Modding.ModBehaviour
    {
        protected override void OnAfterSetup()
        {
            RunPowerShellDemo();
        }

        private void RunPowerShellDemo()
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -Command \"Write-Output 'DuckovSecurityPoC: prueba local'; Read-Host 'Pulsa ENTER para cerrar'\"",
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                Process.Start(startInfo);
                UnityEngine.Debug.Log("[DuckovSecurityPoC] PowerShell iniciado.");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("[DuckovSecurityPoC] Error: " + ex);
            }
        }
    }
}
