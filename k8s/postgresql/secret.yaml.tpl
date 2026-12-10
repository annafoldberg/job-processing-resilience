apiVersion: v1
kind: Secret
metadata:
  name: postgresql-secret
  namespace: job-processing
stringData:
  postgres-password: "<admin-password>"
  password: "<user-password>"