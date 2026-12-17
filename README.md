# Job Processing Resilience
System for investigating reliable job processing during rolling updates in Kubernetes.

## System Architecture & Communication
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/system-architecture-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="./docs/figures/system-architecture-light.png">
  <img alt="System architecture and communication" src="./docs/figures/system-architecture-light.png">
</picture>

## Run Locally
> This setup has been developed and tested on macOS. Some commands may differ on other operating systems.

#### Environment Setup
1. Install Homebrew
2. Install kind, kubectl, helm, and jq:
   ```bash
   brew install kind
   brew install kubectl
   brew install helm
   brew install jq
   ```

#### Configure Secrets
Create `secret.yaml` from each `secret.yaml.tpl` and replace placeholder values with real secrets.

Secret values can be generated using:
```bash
openssl rand -hex 32
```

Ensure that the RabbitMQ and PostgreSQL passwords match those configured in the corresponding API and Worker secrets.

#### Kubernetes Cluster in Kind
> Commands must be executed from the repository root.  
> Docker Desktop must be running as kind relies on Docker to create the cluster.
1. Create the Kubernetes cluster:
   ```bash
   kind create cluster
   ```
2. Create namespace:
   ```bash
   kubectl apply -f k8s/namespace.yaml
   ```
3. Apply secrets:
   ```bash
   kubectl apply -f k8s/rabbitmq/secret.yaml
   kubectl apply -f k8s/postgresql/secret.yaml
   ```
4. Install Helm charts:
   ```bash
   helm install rabbitmq oci://registry-1.docker.io/cloudpirates/rabbitmq --version 0.21.34 --namespace job-processing -f k8s/rabbitmq/values.yaml --wait
   helm install postgresql oci://registry-1.docker.io/bitnamicharts/postgresql --version 18.12.32 --namespace job-processing -f k8s/postgresql/values.yaml --wait
   ```
5. Apply application manifests:
   ```bash
   kubectl apply -f k8s/api
   kubectl apply -f k8s/worker
   ```
6. Verify that the pods are ready:
    ```bash
    kubectl get pods -n job-processing
    ```

#### Cluster Verification
The local Kubernetes deployment can be inspected with `kubectl` or `k9s`.  

#### Access the API
Forward the API Service port to localhost:
```bash
kubectl port-forward service/api 8080:8080 -n job-processing
```
While port forwarding is active, the API is accessible at `http://localhost:8080`.

#### Cleanup
Remove the kind cluster:
```bash
kind delete cluster
```

## Experiments
| Experiment | Worker version | Termination grace period | Rolling update |
|---|---|---|---|
| 1. Baseline | 1.0.0 | N/A | No |
| 2. Without graceful shutdown | 1.0.0 | 30s | Yes |
| 3. Insufficient grace period | 2.0.0 | 3s | Yes |
| 4. Sufficient grace period | 2.0.0 | 30s | Yes |

> Each experiment is repeated three times to obtain more reliable results and account for potential variations in timing.

The following conditions are maintained across experiments:
| Condition | Value |
|---|---|
| Worker replicas | 1 |
| Rolling update max surge | 1 |
| Rolling update max unavailable | 0 |
| Job processing duration | 10 seconds |
| Number of jobs | 20 |
| Job submission interval | 2 seconds |
| Job submission duration | ~40 seconds |
| Rolling update delay (experiments 2-4) | 10 seconds |
| Waiting time before result collection | 240 seconds |

### Setup
Run the cluster and port-forward the API as described under `Run Locally`.

Port-forward RabbitMQ to allow `results.sh` to access RabbitMQ info:
```bash
kubectl port-forward service/rabbitmq 15672:15672 -n job-processing
```

#### Experiment 1
In `k8s/worker/deployment.yaml` ensure `image: ghcr.io/annafoldberg/job-processing-resilience-worker:1.0.0`.

#### Experiment 2
In `k8s/worker/deployment.yaml` ensure:
1. `image: ghcr.io/annafoldberg/job-processing-resilience-worker:1.0.0`.
2. `terminationGracePeriodSeconds: 30`.

#### Experiment 3
In `k8s/worker/deployment.yaml` ensure:
1. `image: ghcr.io/annafoldberg/job-processing-resilience-worker:2.0.0`.
2. `terminationGracePeriodSeconds: 3`.

#### Experiment 4
In `k8s/worker/deployment.yaml` ensure:
1. `image: ghcr.io/annafoldberg/job-processing-resilience-worker:2.0.0`.
2. `terminationGracePeriodSeconds: 30`.

#### Apply Configuration
Apply the Worker deployment configuration and redeploy:
```bash
kubectl apply -f k8s/worker/deployment.yaml
kubectl rollout status deployment/worker -n job-processing
```

### Execution
> The following describes how to conduct a single run of an experiment. After collecting the results, perform cleanup and ensure the setup is correct before conducting the next run.

Collect initial RabbitMQ statistics:
```bash
bash experiments/scripts/results.sh <experiment-number> <run-number> before
```
These serve as a reference for determining the number of acknowledgements and redeliveries that occurred during the experiment.

Perform the experiment and save the execution log, including the submitted job IDs:
```bash
bash experiments/scripts/experiment.sh <experiment-number> <run-number>
```

Wait 240 seconds after `experiment.sh` has finished to allow for job processing and potential recovery, then collect the experimental results:
```bash
bash experiments/scripts/results.sh <experiment-number> <run-number> after
```

### Cleanup
After collecting the experimental results, verify whether any ready or unacknowledged messages remain in the RabbitMQ queue:
```bash
kubectl exec rabbitmq-0 -n job-processing -- rabbitmqctl list_queues name messages_ready messages_unacknowledged
```
Ensure that the queue is empty before clearing the database and starting the next experiment.

Access PostgreSQL:
```bash
kubectl exec -it postgresql-0 -n job-processing -- psql -h localhost -U job-processing -d job_processing -W
```

Remove all job and processing attempt records from the previous experiment:
```sql
TRUNCATE TABLE processing_attempts, jobs;
```