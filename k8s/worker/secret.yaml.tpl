apiVersion: v1
kind: Secret
metadata:
  name: worker-secret
  namespace: job-processing
stringData: 
  RabbitMQ__Password: "<password>"
  JobProcessingDatabase__Password: "<user-password>"