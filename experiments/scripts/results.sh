#!/usr/bin/env bash
set -euo pipefail

EXPERIMENT_NUMBER="${1:-}"
RUN_NUMBER="${2:-}"
OBSERVATION_STAGE="${3:-}"

# Validate arguments
if [[ ! "$EXPERIMENT_NUMBER" =~ ^[1-4]$ ||
      ! "$RUN_NUMBER" =~ ^[1-3]$ ||
      ( "$OBSERVATION_STAGE" != "before" && "$OBSERVATION_STAGE" != "after" ) ]]; then
    echo "Usage: bash scripts/results.sh <1-4> <1-3> <before|after>"
    exit 1
fi

# Create results directory
RESULTS_DIR="experiments/results/experiment-$EXPERIMENT_NUMBER-run-$RUN_NUMBER"
mkdir -p "$RESULTS_DIR"

# Collect RabbitMQ statistics
RABBITMQ_PASSWORD=$(kubectl get secret rabbitmq-secret \
    -n job-processing \
    -o jsonpath='{.data.password}' | base64 -d)

curl -sS --fail \
    -u "job-processing:$RABBITMQ_PASSWORD" \
    http://localhost:15672/api/queues/%2F/worker.job-requested |
    jq '{
        ack: (.message_stats.ack // 0),
        redeliver: (.message_stats.redeliver // 0),
        messages_ready,
        messages_unacknowledged
    }' > "$RESULTS_DIR/rabbitmq-$OBSERVATION_STAGE.json"

# Collect database records and summarize
if [[ "$OBSERVATION_STAGE" == "after" ]]; then

    POSTGRES_PASSWORD=$(kubectl get secret postgresql-secret \
        -n job-processing \
        -o jsonpath='{.data.password}' | base64 -d)

    query() {
        kubectl exec postgresql-0 -n job-processing -- \
            env PGPASSWORD="$POSTGRES_PASSWORD" \
            psql -h localhost -U job-processing -d job_processing -v ON_ERROR_STOP=1 "$@"
    }

    query --csv -c "
        SELECT * FROM jobs
        ORDER BY requested_at;
    " > "$RESULTS_DIR/jobs.csv"

    query --csv -c "
        SELECT * FROM processing_attempts
        ORDER BY started_at;
    " > "$RESULTS_DIR/processing-attempts.csv"

    query -c "
        SELECT
            COUNT(*) AS registered_jobs,
            COUNT(completed_at) AS completed_jobs
        FROM jobs;

        SELECT
            COUNT(*) AS total_attempts,
            COUNT(completed_at) AS completed_attempts,
            COUNT(*) FILTER (
                WHERE completed_at IS NULL AND skipped_at IS NULL
            ) AS incomplete_attempts,
            COUNT(*) FILTER (
                WHERE redelivered = true
            ) AS redelivered_attempts,
            COUNT(skipped_at) AS skipped_attempts
        FROM processing_attempts;
    " > "$RESULTS_DIR/summary.txt"
fi

echo "Results saved in $RESULTS_DIR"