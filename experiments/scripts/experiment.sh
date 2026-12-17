#!/usr/bin/env bash
set -eu

EXPERIMENT_NUMBER="${1:-}"
RUN_NUMBER="${2:-}"

# Define conditions
JOB_COUNT=20
SUBMISSION_INTERVAL=2
ROLLOUT_DELAY=10

# Validate arguments
if [[ ! "$EXPERIMENT_NUMBER" =~ ^[1-4]$ ||
      ! "$RUN_NUMBER" =~ ^[1-3]$ ]]; then
    echo "Usage: bash scripts/experiment.sh <1-4> <1-3>"
    exit 1
fi

# Create results directory
RESULTS_DIR="experiments/results/experiment-$EXPERIMENT_NUMBER-run-$RUN_NUMBER"
mkdir -p "$RESULTS_DIR"

# Save experiment output
exec > >(tee "$RESULTS_DIR/experiment.log") 2>&1

# Function for continuous job submission
submit_jobs() {
    for ((i = 1; i <= JOB_COUNT; i++)); do
        echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Job $i"
        curl -sS --fail -X POST http://localhost:8080/jobs
        echo

        sleep "$SUBMISSION_INTERVAL"
    done
}

# Submit jobs in the background to allow for deployment during job submission
submit_jobs &

# Store the process ID of the background submission process
SUBMISSION_PID=$!

# Perform a rolling update if relevant to experiment
if [[ "$EXPERIMENT_NUMBER" -gt 1 ]]; then
    sleep "$ROLLOUT_DELAY"
    echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Triggering rolling update"
    kubectl rollout restart deployment/worker -n job-processing
    kubectl rollout status deployment/worker -n job-processing
    echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Rolling update completed"
fi

# Wait for all job submissions to finish
wait "$SUBMISSION_PID"
echo "[$(date -u +%Y-%m-%dT%H:%M:%SZ)] Job submission completed"