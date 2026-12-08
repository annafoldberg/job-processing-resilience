apiVersion: v1
kind: Secret
metadata:
  name: api-secret
  namespace: job-processing
stringData: 
  RabbitMQ__Password: "<password>"