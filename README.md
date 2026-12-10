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