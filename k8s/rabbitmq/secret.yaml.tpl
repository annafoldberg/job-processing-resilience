apiVersion: v1
kind: Secret
metadata:
  name: rabbitmq-secret
  namespace: job-processing
stringData: 
  password: "<password>"
  erlang-cookie: "<erlang-cookie>"