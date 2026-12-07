# Job Processing Resilience


## Run Locally
> This setup has been developed and tested on macOS. Some commands may differ on other operating systems.

#### Environment Setup
1. Install Homebrew
2. Install kind, kubectl, and helm:
   ```bash
   brew install kind
   brew install kubectl
   brew install helm
   ```

#### Configure Secrets
Create `secret.yaml` from `secret.yaml.tpl` and replace placeholder values with real secrets.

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
3. Apply RabbitMQ secret:
   ```bash
   kubectl apply -f k8s/rabbitmq/secret.yaml
   ```
4. Install RabbitMQ Helm chart:
   ```bash
   helm install rabbitmq oci://registry-1.docker.io/cloudpirates/rabbitmq --namespace job-processing -f k8s/rabbitmq/values.yaml
   ```
5. Verify that the pod is running:
    ```bash
    kubectl get pods -A
    ```

#### Cluster Verification
The local Kubernetes deployment can be inspected with `kubectl` or `k9s`.  

#### Cleanup
Remove the kind cluster:
```bash
kind delete cluster
```