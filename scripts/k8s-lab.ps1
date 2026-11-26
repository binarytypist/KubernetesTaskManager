<#
.SYNOPSIS
    Hands-on Kubernetes learning lab for TaskManager API.
.EXAMPLE
    .\scripts\k8s-lab.ps1 -Step deploy
    .\scripts\k8s-lab.ps1 -Step loadbalance
    .\scripts\k8s-lab.ps1 -Step selfheal
    .\scripts\k8s-lab.ps1 -Step rolling-update
    .\scripts\k8s-lab.ps1 -Step cleanup
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("deploy", "loadbalance", "selfheal", "scale", "rolling-update", "cleanup")]
    [string]$Step
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
Add-Type -AssemblyName System.Net.Http

$repoRoot = Split-Path -Parent $PSScriptRoot
$apiDir = Join-Path $repoRoot "src\TaskManager.Api"
$k8sDir = Join-Path $repoRoot "kubernetes"
$baseUrl = "http://localhost:30080"

function Invoke-FreshHealthRequest {
    $handler = [System.Net.Http.HttpClientHandler]::new()
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds(3)
    $client.DefaultRequestHeaders.ConnectionClose = $true
    try {
        $resp = $client.GetAsync("$baseUrl/health").GetAwaiter().GetResult()
        $body = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $json = $body | ConvertFrom-Json
        return [pscustomobject]@{
            StatusCode   = [int]$resp.StatusCode
            PodName      = $json.podName
            ImageVersion = $json.imageVersion
            Environment  = $json.environment
            TaskCount    = $json.taskCount
        }
    }
    finally {
        $client.Dispose()
        $handler.Dispose()
    }
}

switch ($Step) {
    "deploy" {
        Write-Host "==> Building taskmanager-api:v1..." -ForegroundColor Cyan
        docker build --build-arg IMAGE_VERSION=v1 -t taskmanager-api:v1 $apiDir

        Write-Host "==> Applying ConfigMap, Deployment, and Service..." -ForegroundColor Cyan
        kubectl apply -f (Join-Path $k8sDir "configmap.yaml")
        kubectl apply -f (Join-Path $k8sDir "deployment.yaml")
        kubectl apply -f (Join-Path $k8sDir "service.yaml")

        Write-Host "==> Waiting for all 3 replicas to become Ready..." -ForegroundColor Cyan
        kubectl rollout status deployment/taskmanager-api
        kubectl get pods -l app=taskmanager-api -o wide
        Write-Host "`nOpen in browser: $baseUrl" -ForegroundColor Green
    }

    "loadbalance" {
        Write-Host "==> Sending 15 requests (fresh TCP connection each) to $baseUrl/health..." -ForegroundColor Cyan
        $results = 1..15 | ForEach-Object {
            $r = Invoke-FreshHealthRequest
            Write-Host ("  #{0:D2} -> HTTP {1} | Pod: {2} | Image: {3}" -f $_, $r.StatusCode, $r.PodName, $r.ImageVersion)
            $r
        }

        Write-Host "`n==> Request distribution across Pods:" -ForegroundColor Green
        $results | Group-Object PodName | Select-Object @{Name="PodName";Expression={$_.Name}}, Count | Format-Table -AutoSize
    }

    "selfheal" {
        Write-Host "==> Current Pods before simulated failure:" -ForegroundColor Cyan
        kubectl get pods -l app=taskmanager-api

        Write-Host "`n==> Triggering POST /health/simulate-failure on one Pod..." -ForegroundColor Yellow
        $res = Invoke-RestMethod -Method Post -Uri "$baseUrl/health/simulate-failure"
        Write-Host "  Response: $($res.message)" -ForegroundColor Yellow

        Write-Host "`n==> Watching Kubernetes detect 503 and restart the unhealthy Pod (Ctrl+C to stop early)..." -ForegroundColor Cyan
        for ($i = 1; $i -le 12; $i++) {
            Start-Sleep -Seconds 5
            Write-Host "--- Check $i/12 ($($i * 5)s elapsed) ---" -ForegroundColor DarkGray
            kubectl get pods -l app=taskmanager-api
        }
    }

    "scale" {
        Write-Host "==> Scaling down to 1 replica..." -ForegroundColor Cyan
        kubectl scale deployment/taskmanager-api --replicas=1
        kubectl rollout status deployment/taskmanager-api
        kubectl get pods -l app=taskmanager-api

        Write-Host "`n==> Scaling back up to 3 replicas..." -ForegroundColor Cyan
        kubectl scale deployment/taskmanager-api --replicas=3
        kubectl rollout status deployment/taskmanager-api
        kubectl get pods -l app=taskmanager-api
    }

    "rolling-update" {
        Write-Host "==> Building taskmanager-api:v2..." -ForegroundColor Cyan
        docker build --build-arg IMAGE_VERSION=v2 -t taskmanager-api:v2 $apiDir

        Write-Host "==> Starting zero-downtime update from v1 -> v2..." -ForegroundColor Cyan
        kubectl set image deployment/taskmanager-api taskmanager-api=taskmanager-api:v2

        $failures = 0
        $seen = @()
        for ($i = 1; $i -le 30; $i++) {
            try {
                $r = Invoke-FreshHealthRequest
                $seen += $r.ImageVersion
                Write-Host ("  Poll #{0:D2}: HTTP {1} | Image={2} | Pod={3}" -f $i, $r.StatusCode, $r.ImageVersion, $r.PodName)
                if ($r.StatusCode -ne 200) { $failures++ }
            }
            catch {
                $failures++
                Write-Host ("  Poll #{0:D2}: FAILED - {1}" -f $i, $_.Exception.Message) -ForegroundColor Red
            }

            $ready = kubectl get deployment taskmanager-api -o jsonpath="{.status.updatedReplicas}/{.status.readyReplicas}"
            if ($ready -eq "3/3" -and $i -ge 8) { break }
            Start-Sleep -Milliseconds 400
        }

        kubectl rollout status deployment/taskmanager-api
        Write-Host "`n==> Summary: Failed requests during rolling update = $failures" -ForegroundColor Green
        Write-Host "    Roll back anytime with: kubectl rollout undo deployment/taskmanager-api" -ForegroundColor DarkGray
    }

    "cleanup" {
        Write-Host "==> Removing TaskManager Kubernetes resources..." -ForegroundColor Yellow
        kubectl delete -f (Join-Path $k8sDir "service.yaml") --ignore-not-found
        kubectl delete -f (Join-Path $k8sDir "deployment.yaml") --ignore-not-found
        kubectl delete -f (Join-Path $k8sDir "configmap.yaml") --ignore-not-found
        kubectl delete -f (Join-Path $k8sDir "pod.yaml") --ignore-not-found
    }
}
