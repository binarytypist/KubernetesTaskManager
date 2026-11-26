# Task Manager API — .NET 10 + Docker + Kubernetes

A beginner-friendly **Task Management API** built with **C# 14 / ASP.NET Core (.NET 10)**, containerized with **Docker**, and deployed to **Kubernetes (Docker Desktop)**. It uses thread-safe in-memory storage and a built-in browser dashboard so you can inspect replicas, ConfigMaps, liveness probes, scaling, and rolling updates in action.

> **New to Kubernetes?** Read **[KUBERNETES_STUDY_GUIDE.md](KUBERNETES_STUDY_GUIDE.md)** for a plain-English explanation of *why* Kubernetes exists, architecture diagrams, YAML breakdowns, and the stateless vs. stateful lesson. You can also run automated labs with **[scripts/k8s-lab.ps1](scripts/k8s-lab.ps1)**.

## Project Structure

```text
TaskManager/
├── src/
│   └── TaskManager.Api/
│       ├── Controllers/
│       │   ├── DashboardController.cs
│       │   ├── HealthController.cs
│       │   └── TasksController.cs
│       ├── Models/
│       │   ├── DashboardViewModel.cs
│       │   └── TaskItem.cs
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── Services/
│       │   ├── InMemoryTaskStore.cs
│       │   └── PodHealthService.cs
│       ├── Views/
│       │   ├── Dashboard/
│       │   │   └── Index.cshtml
│       │   └── _ViewImports.cshtml
│       ├── wwwroot/
│       │   ├── css/
│       │   │   └── dashboard.css
│       │   └── js/
│       │       └── dashboard.js
│       ├── appsettings.json
│       ├── Dockerfile
│       ├── Program.cs
│       └── TaskManager.Api.csproj
├── kubernetes/
│   ├── pod.yaml
│   ├── configmap.yaml
│   ├── deployment.yaml
│   └── service.yaml
├── scripts/
│   └── k8s-lab.ps1
├── KUBERNETES_STUDY_GUIDE.md
├── TaskManager.sln
└── README.md
```

## API Endpoints

| Method | Path | Description |
| :--- | :--- | :--- |
| `GET` | `/` | Interactive browser UI showing tasks and active Pod hostname |
| `GET` | `/tasks` | Get all tasks |
| `GET` | `/tasks/{id}` | Get a task by GUID |
| `POST` | `/tasks` | Create a task (`{ "title": "...", "description": "..." }`) |
| `DELETE` | `/tasks/{id}` | Delete a task by GUID |
| `GET` | `/health` | Health check returning status, Pod name, version, and task count |
| `POST` | `/health/simulate-failure` | Flips `/health` to `503` on the current Pod to test Kubernetes Liveness Probes |

---

## Quick Start (Local .NET Run)

This project targets **.NET 10 (`net10.0`)** with **C# 14 (`<LangVersion>14</LangVersion>`)**.

### Option 1: From the `TaskManager/` root folder
```powershell
dotnet build TaskManager.sln
dotnet run --project src/TaskManager.Api
```

### Option 2: From Visual Studio / Rider / VS Code
- Open `TaskManager.sln` and press **F5** (or **Run**).

### Option 3: Inside the project folder
```powershell
cd src/TaskManager.Api
dotnet run
```

Open `http://localhost:5080` in your browser, or test with PowerShell:

```powershell
Invoke-RestMethod http://localhost:5080/health
Invoke-RestMethod http://localhost:5080/tasks
```

---

## Build the Docker Image

From the `TaskManager/` root directory:

```powershell
docker build -t taskmanager-api:v1 src/TaskManager.Api
```

> Make sure **Docker Desktop -> Settings -> Kubernetes -> Enable Kubernetes** is checked and running (`kubectl get nodes`).

---

## Kubernetes Learning Path (Steps 1–8)

### Step 1: Pod — Run your API

A **Pod** is the smallest deployable unit in Kubernetes. Start a single Pod directly:

```powershell
kubectl apply -f kubernetes/pod.yaml
kubectl get pods
kubectl port-forward pod/taskmanager-pod 8080:8080
```

Visit `http://localhost:8080/health` in your browser. Press `Ctrl+C` to stop port-forwarding, then delete the standalone Pod before creating the Deployment:

```powershell
kubectl delete -f kubernetes/pod.yaml
```

### Step 2: Deployment — Manage your API

A **Deployment** manages Pods for you, automatically recreating them if they crash or get deleted. First apply the ConfigMap (used by the Deployment), then apply the Deployment:

```powershell
kubectl apply -f kubernetes/configmap.yaml
kubectl apply -f kubernetes/deployment.yaml
kubectl get deployments
kubectl get pods
```

### Step 3: Service — Access your API

Pods have ephemeral IP addresses. A **Service** provides a stable endpoint and load-balances traffic across matching Pods. `kubernetes/service.yaml` exposes a `NodePort` on port `30080`:

```powershell
kubectl apply -f kubernetes/service.yaml
kubectl get services
```

Open **http://localhost:30080** in your browser!

### Step 4: Replicas — Run 3 API instances

`kubernetes/deployment.yaml` sets `replicas: 3`. Verify all 3 Pods are running:

```powershell
kubectl get pods -l app=taskmanager-api
```

Call `http://localhost:30080/health` multiple times in PowerShell or click **Check /health** in the browser UI — watch `podName` change as Kubernetes load-balances across replicas:

```powershell
1..6 | ForEach-Object { (Invoke-RestMethod http://localhost:30080/health).podName }
```

> Notice: Because storage is in-memory per Pod, tasks created on one replica only exist in that replica's memory.

### Step 5: ConfigMap — Configure the API

`kubernetes/configmap.yaml` injects `TaskSettings__*` environment variables into every container. Edit a value in `kubernetes/configmap.yaml` (for example `TaskSettings__AppName`), then apply and restart the Deployment to pick up the new configuration without rebuilding the Docker image:

```powershell
kubectl apply -f kubernetes/configmap.yaml
kubectl rollout restart deployment/taskmanager-api
kubectl rollout status deployment/taskmanager-api
```

Refresh `http://localhost:30080/health` to see the updated settings.

### Step 6: Liveness Probe — Detect application failures

`kubernetes/deployment.yaml` configures a `livenessProbe` and `readinessProbe` on `GET /health`. Trigger a simulated failure on one Pod:

```powershell
Invoke-RestMethod -Method Post http://localhost:30080/health/simulate-failure
kubectl get pods -l app=taskmanager-api -w
```

Within ~30 seconds (`periodSeconds: 10`, `failureThreshold: 3`), Kubernetes detects the `503` responses, kills the unhealthy container, and increments the `RESTARTS` count while healthy replicas keep serving traffic.

### Step 7: Scaling — Increase instances from 1 to 3

Scale down to 1 instance and back up to 3 (or 5) without editing YAML:

```powershell
kubectl scale deployment/taskmanager-api --replicas=1
kubectl get pods -l app=taskmanager-api

kubectl scale deployment/taskmanager-api --replicas=3
kubectl get pods -l app=taskmanager-api
```

### Step 8: Rolling Update — Update without stopping the application

`kubernetes/deployment.yaml` uses `RollingUpdate` with `maxSurge: 1` and `maxUnavailable: 0`, ensuring zero downtime during updates.

1. Build `v2` (no source edits needed — `IMAGE_VERSION` is injected at build time):

   ```powershell
   docker build --build-arg IMAGE_VERSION=v2 -t taskmanager-api:v2 src/TaskManager.Api
   ```

2. Trigger the rolling update and watch Kubernetes replace Pods one by one:

   ```powershell
   kubectl set image deployment/taskmanager-api taskmanager-api=taskmanager-api:v2
   kubectl rollout status deployment/taskmanager-api
   ```

3. If you ever need to roll back:

   ```powershell
   kubectl rollout undo deployment/taskmanager-api
   ```

---

## Clean Up

Remove all Kubernetes resources created in this tutorial:

```powershell
kubectl delete -f kubernetes/service.yaml
kubectl delete -f kubernetes/deployment.yaml
kubectl delete -f kubernetes/configmap.yaml
```
