# Kubernetes Study Guide: Why It Exists & How It Works (with TaskManager API)

Most beginners learn Kubernetes commands (`kubectl apply`, `kubectl get pods`) without understanding **what real problem each piece solves**. This guide connects every concept in this repo to the actual production problem you would hit if you ran your .NET API without Kubernetes.

---

## 1. Why Not Just Run `dotnet run` or `docker run`?

Imagine you deployed `TaskManager.Api` with a single `docker run -p 8080:8080 taskmanager-api:v1` command on a server:

| Real-World Problem | What Happens Without Kubernetes | How Kubernetes Solves It |
| :--- | :--- | :--- |
| **1. Process hangs or crashes** | Your API freezes (deadlock, OOM) and stays down until a human wakes up and restarts it. | **Deployment + Liveness Probe** automatically detects `/health` returning non-200 and restarts the container. |
| **2. Traffic spikes** | One container saturates CPU; users time out. Starting 2 more containers means manually picking new ports (`8081`, `8082`) and configuring an external load balancer. | **Deployment Replicas + Service** runs `N` identical Pods on the same port (`8080`) behind one stable Service IP/port (`30080`). |
| **3. Deploying `v2` causes downtime** | You `docker stop` v1, then `docker start` v2 — requests fail during the gap. | **Rolling Update + Readiness Probe** starts `v2` Pods, waits until `/health` returns `200`, shifts traffic, and only then terminates `v1` Pods (`maxUnavailable: 0`). |
| **4. Changing settings per environment** | Baking `MaxTasks=50` or `Environment=Prod` into `appsettings.json` forces rebuilding Docker images for Dev/Staging/Prod. | **ConfigMap** injects environment variables at runtime so the *exact same* container image runs everywhere. |
| **5. Containers have changing IPs** | Every restarted container gets a brand new IP address. Other services don't know where to connect. | **Service** uses label selectors (`app: taskmanager-api`) to route traffic to whichever Pods are currently healthy. |

---

## 2. How All the Pieces Fit Together

```mermaid
flowchart LR
    User["Browser / Client\nhttp://localhost:30080"] --> Svc["Service (NodePort :30080 -> :8080)\nselector: app=taskmanager-api"]
    Svc --> P1["Pod 1\ntaskmanager-api:v1\n:8080"]
    Svc --> P2["Pod 2\ntaskmanager-api:v1\n:8080"]
    Svc --> P3["Pod 3\ntaskmanager-api:v1\n:8080"]
    Dep["Deployment (replicas: 3)\nRollingUpdate + Probes"] -. manages .-> P1
    Dep -. manages .-> P2
    Dep -. manages .-> P3
    CM["ConfigMap (taskmanager-config)\nAppName, Environment, MaxTasks"] -. injects env vars .-> P1
    CM -. injects env vars .-> P2
    CM -. injects env vars .-> P3
```

---

## 3. Plain-English Breakdown of Every YAML File

### `kubernetes/pod.yaml` (Concept 1: Pod)
- A **Pod** wraps one or more containers that share a network IP and lifecycle.
- Notice `imagePullPolicy: IfNotPresent` — tells Docker Desktop Kubernetes to use the `taskmanager-api:v1` image you built locally instead of trying to download it from Docker Hub.
- **Why we don't stop at a Pod**: If you run `kubectl delete pod taskmanager-pod`, it is gone forever. A Pod alone has no self-healing and no scaling.

### `kubernetes/deployment.yaml` (Concepts 2, 4, 6, 7, 8)
- `replicas: 3`: Desired state = always keep 3 healthy Pods running.
- `selector.matchLabels: { app: taskmanager-api }`: How the Deployment knows which Pods it owns. Must match `template.metadata.labels`.
- `strategy.type: RollingUpdate`:
  - `maxSurge: 1`: Allows creating 1 extra Pod (`4` total briefly) during an update.
  - `maxUnavailable: 0`: Never drops below `3` healthy Pods during an update -> **zero downtime**.
- `envFrom -> configMapRef: taskmanager-config`: Injects every key from the ConfigMap as an environment variable inside the container.
- `readinessProbe` vs `livenessProbe` on `GET /health`:
  - **Readiness Probe** (*"Can this Pod take traffic yet?"*): If it fails, Kubernetes removes the Pod from the **Service** load balancer immediately so users don't get errors while the app is starting up.
  - **Liveness Probe** (*"Is this Pod stuck/broken?"*): If it fails 3 times in a row (`failureThreshold: 3`), Kubernetes **kills and restarts** the container.

### `kubernetes/service.yaml` (Concept 3: Service)
- `selector: { app: taskmanager-api }`: Connects the Service to all **Ready** Pods with that label.
- Ports explained:
  - `port: 80`: Internal cluster port if another service inside Kubernetes calls `http://taskmanager-service`.
  - `targetPort: 8080`: Port ASP.NET Core listens on inside the container (`ASPNETCORE_HTTP_PORTS=8080`).
  - `nodePort: 30080`: External port opened on Docker Desktop's host so your browser can visit `http://localhost:30080`.

### `kubernetes/configmap.yaml` (Concept 5: ConfigMap)
- ASP.NET Core's configuration system automatically reads environment variables and replaces `__` (double underscore) with `:` (JSON section nesting).
- So `TaskSettings__MaxTasks: "50"` in `ConfigMap` overrides `TaskSettings.MaxTasks` in `appsettings.json` without touching code or rebuilding the image!

---

## 4. Hands-On Labs: Seeing Real Behavior

You can run the guided script [scripts/k8s-lab.ps1](scripts/k8s-lab.ps1) or run the commands yourself.

### Lab A — Watch Load Balancing Across Replicas (and Understand Stateless Apps!)
1. Deploy with `3` replicas and run:
   ```powershell
   .\scripts\k8s-lab.ps1 -Step loadbalance
   ```
2. You will see responses spread across 3 different `podName` values (for example `taskmanager-api-7c9d...-abcde`, `...-fghij`, `...-klmno`).
3. **Important Real-World Lesson (Stateless vs. Stateful)**:
   - Open `http://localhost:30080`, create a task, and then call `/tasks` several times.
   - Because `InMemoryTaskStore` lives inside each Pod's RAM, **only the Pod that received your `POST /tasks` has that task!**
   - **Takeaway**: In real Kubernetes systems, API Pods must be **stateless** — store tasks in an external database (PostgreSQL, SQL Server, Redis) so any replica returns the exact same data.

> **Why did refreshing my browser sometimes hit the same Pod?**
> Browsers keep a TCP connection open (`HTTP Keep-Alive`), and Kubernetes `Service` (`kube-proxy`) balances *new TCP connections* (L4), not individual HTTP requests over an already-open socket. Using `-Step loadbalance` opens a fresh connection per request so you can clearly observe all 3 Pods responding.

### Lab B — Watch Self-Healing When a Pod Fails
1. Run:
   ```powershell
   .\scripts\k8s-lab.ps1 -Step selfheal
   ```
2. The script calls `POST /health/simulate-failure` on one Pod, making its `/health` endpoint return `503 Service Unavailable`.
3. Watch what Kubernetes does automatically:
   - Within ~15s (`readinessProbe`), Kubernetes stops routing user traffic to the broken Pod.
   - Within ~30s (`livenessProbe`), Kubernetes kills the broken container and starts a clean one (`RESTARTS` increments from `0` to `1`).
   - Throughout the failure, the other 2 Pods continue serving traffic normally.

### Lab C — Prove Zero-Downtime Rolling Update (`v1` -> `v2`)
1. Run:
   ```powershell
   .\scripts\k8s-lab.ps1 -Step rolling-update
   ```
2. This script:
   - Builds `taskmanager-api:v2` with `--build-arg IMAGE_VERSION=v2`.
   - Polls `http://localhost:30080/health` every 250ms while updating the Deployment image.
   - Prints each response showing `v1` Pods gradually giving way to `v2` Pods with **0 failed HTTP requests**.
3. Want to roll back instantly if `v2` had a bug?
   ```powershell
   kubectl rollout undo deployment/taskmanager-api
   ```

---

## 5. Troubleshooting Cheat Sheet

| Symptom | Likely Cause | Command to Inspect |
| :--- | :--- | :--- |
| Pod stuck in `ImagePullBackOff` | Image wasn't built locally or tag doesn't match `deployment.yaml` | `kubectl describe pod <pod-name>` (check Events), verify `docker images` shows `taskmanager-api:v1` |
| Pod in `CrashLoopBackOff` | App threw an exception on startup | `kubectl logs <pod-name> --previous` |
| Service returns connection refused | `selector` label doesn't match Pod label, or Pods aren't Ready yet | `kubectl get endpoints taskmanager-service` |
| ConfigMap edit didn't take effect | Pods only read `envFrom` at startup | `kubectl rollout restart deployment/taskmanager-api` |
