#!/bin/bash

# E-Commerce Hub Production Deployment Script
# This script deploys the entire stack in production mode

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Script directory
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DOCKER_DIR="$(dirname "$SCRIPT_DIR")"
PROJECT_ROOT="$(dirname "$DOCKER_DIR")"

echo -e "${BLUE}================================================${NC}"
echo -e "${BLUE}E-Commerce Hub - Production Deployment${NC}"
echo -e "${BLUE}================================================${NC}"

# Function to print colored output
print_status() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Check if running as root (required for production)
if [[ $EUID -eq 0 ]]; then
    print_warning "Running as root. Make sure this is intended for production deployment."
fi

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    print_error "Docker is not running. Please start Docker and try again."
    exit 1
fi

# Check if Docker Compose is available
if ! command -v docker-compose > /dev/null 2>&1; then
    print_error "Docker Compose is not installed. Please install Docker Compose and try again."
    exit 1
fi

# Check if environment file exists
ENV_FILE="$DOCKER_DIR/.env.prod"
if [[ ! -f "$ENV_FILE" ]]; then
    print_error "Production environment file not found: $ENV_FILE"
    print_error "Please create the environment file with required variables."
    exit 1
fi

# Change to docker directory
cd "$DOCKER_DIR"

print_status "Loading production environment..."
set -a
source "$ENV_FILE"
set +a

# Validate required environment variables
REQUIRED_VARS=(
    "POSTGRES_USER"
    "POSTGRES_PASSWORD"
    "RABBITMQ_USER"
    "RABBITMQ_PASSWORD"
    "RABBITMQ_ERLANG_COOKIE"
    "JWT_SECRET_KEY"
    "GRAFANA_ADMIN_USER"
    "GRAFANA_ADMIN_PASSWORD"
)

for var in "${REQUIRED_VARS[@]}"; do
    if [[ -z "${!var}" ]]; then
        print_error "Required environment variable $var is not set."
        exit 1
    fi
done

print_status "Environment validation passed."

# Create production data directories
print_status "Creating production data directories..."
sudo mkdir -p /data/{postgres,rabbitmq,redis,prometheus,grafana,loki,jaeger,alertmanager,nginx/logs}
sudo mkdir -p /backups

# Set proper ownership and permissions
print_status "Setting permissions for production data directories..."
sudo chown -R 999:999 /data/postgres
sudo chown -R 999:999 /data/rabbitmq
sudo chown -R 999:999 /data/redis
sudo chown -R 65534:65534 /data/prometheus
sudo chown -R 472:472 /data/grafana
sudo chown -R 10001:10001 /data/loki
sudo chown -R 10001:10001 /data/jaeger
sudo chown -R 65534:65534 /data/alertmanager
sudo chown -R 101:101 /data/nginx

# Set secure permissions
sudo chmod 750 /data/*
sudo chmod 700 /backups

# Pull latest images
print_status "Pulling latest Docker images..."
docker-compose -f docker-compose.prod.yml pull

# Build custom images with production optimizations
print_status "Building production microservice images..."
docker-compose -f docker-compose.prod.yml build --no-cache

# Create backup of current deployment
if docker-compose -f docker-compose.prod.yml ps -q | grep -q .; then
    print_status "Creating backup of current deployment..."
    BACKUP_DIR="/backups/pre-deployment-$(date +%Y%m%d_%H%M%S)"
    sudo mkdir -p "$BACKUP_DIR"
    
    # Backup databases
    docker-compose -f docker-compose.prod.yml exec -T postgres pg_dumpall -U "$POSTGRES_USER" > "$BACKUP_DIR/postgres_backup.sql" 2>/dev/null || true
    
    # Backup Redis
    docker-compose -f docker-compose.prod.yml exec -T redis redis-cli --rdb /tmp/dump.rdb 2>/dev/null || true
    docker cp $(docker-compose -f docker-compose.prod.yml ps -q redis):/tmp/dump.rdb "$BACKUP_DIR/redis_backup.rdb" 2>/dev/null || true
    
    print_status "Backup created at: $BACKUP_DIR"
fi

# Rolling update strategy
print_status "Starting rolling deployment..."

# Start infrastructure services
print_status "Deploying infrastructure services..."
docker-compose -f docker-compose.prod.yml up -d postgres redis rabbitmq

# Wait for infrastructure to be ready
print_status "Waiting for infrastructure services..."
sleep 60

# Verify infrastructure health
MAX_RETRIES=30
RETRY_COUNT=0
while [[ $RETRY_COUNT -lt $MAX_RETRIES ]]; do
    if docker-compose -f docker-compose.prod.yml ps | grep -E "(postgres|redis|rabbitmq)" | grep -q "healthy"; then
        break
    fi
    print_status "Waiting for infrastructure services to be healthy... ($((RETRY_COUNT + 1))/$MAX_RETRIES)"
    sleep 10
    ((RETRY_COUNT++))
done

if [[ $RETRY_COUNT -eq $MAX_RETRIES ]]; then
    print_error "Infrastructure services failed to become healthy within expected time."
    exit 1
fi

# Start monitoring services
print_status "Deploying monitoring services..."
docker-compose -f docker-compose.prod.yml up -d prometheus grafana loki promtail jaeger alertmanager

# Wait for monitoring services
sleep 30

# Deploy microservices with rolling update
SERVICES=("payment-service" "notification-service" "stock-service" "order-service" "api-gateway")

for service in "${SERVICES[@]}"; do
    print_status "Deploying $service..."
    docker-compose -f docker-compose.prod.yml up -d --no-deps "$service"
    
    # Wait for service to be healthy
    RETRY_COUNT=0
    while [[ $RETRY_COUNT -lt 20 ]]; do
        if docker-compose -f docker-compose.prod.yml ps "$service" | grep -q "healthy"; then
            break
        fi
        print_status "Waiting for $service to be healthy... ($((RETRY_COUNT + 1))/20)"
        sleep 15
        ((RETRY_COUNT++))
    done
    
    if [[ $RETRY_COUNT -eq 20 ]]; then
        print_error "$service failed to become healthy."
        exit 1
    fi
    
    print_status "$service deployed successfully."
done

# Deploy nginx load balancer
print_status "Deploying Nginx load balancer..."
docker-compose -f docker-compose.prod.yml up -d nginx

# Final health check
print_status "Performing final health check..."
sleep 30

# Display deployment status
print_status "Checking service status..."
docker-compose -f docker-compose.prod.yml ps

# Test application endpoints
print_status "Testing application endpoints..."
if curl -f -s http://localhost/health > /dev/null; then
    print_status "Health check endpoint is responding."
else
    print_warning "Health check endpoint is not responding. Check service logs."
fi

# Cleanup old images
print_status "Cleaning up old Docker images..."
docker image prune -f

echo -e "\n${GREEN}================================================${NC}"
echo -e "${GREEN}Production Deployment Completed Successfully!${NC}"
echo -e "${GREEN}================================================${NC}"

echo -e "\n${BLUE}Production Services Status:${NC}"
docker-compose -f docker-compose.prod.yml ps

echo -e "\n${BLUE}Important Production URLs:${NC}"
echo "  - Application: https://your-domain.com"
echo "  - Grafana: https://monitoring.your-domain.com"
echo "  - Prometheus: https://metrics.your-domain.com"
echo "  - Jaeger: https://tracing.your-domain.com"

echo -e "\n${YELLOW}Post-Deployment Tasks:${NC}"
echo "  1. Configure SSL certificates in nginx/ssl/"
echo "  2. Update DNS records to point to this server"
echo "  3. Configure backup schedules"
echo "  4. Set up log rotation"
echo "  5. Configure monitoring alerts"

echo -e "\n${BLUE}To view logs:${NC}"
echo "  docker-compose -f docker-compose.prod.yml logs -f [service-name]"

echo -e "\n${BLUE}To scale services:${NC}"
echo "  docker-compose -f docker-compose.prod.yml up -d --scale order-service=5"

print_status "Production deployment completed!"