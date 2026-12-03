#!/bin/sh
cd infra
docker build --tag resolverredis -f ./redis/Dockerfile ./redis/
docker build --tag resolversdk -f ./sdk/Dockerfile ../
docker build --tag resolver -f ../BtDamageResolver/src/BtDamageResolver.Server/Dockerfile ../
docker build --tag resolverdataimporter -f ../BtDamageResolver/tools/BtDamageResolver.DataImporter/Dockerfile ../
docker build --tag resolverdataexporter -f ../BtDamageResolver/tools/BtDamageResolver.DataExporter/Dockerfile ../
docker build --tag resolverclient -f ../BtDamageResolverClient/src/BtDamageResolver.Client/Dockerfile ../

docker compose down
docker compose up -d
cd ..
