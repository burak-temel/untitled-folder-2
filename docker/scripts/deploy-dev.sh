#!/bin/bash

# E-Commerce Hub Development Deployment Script
# This script deploys the entire stack in development mode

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
echo -e "${BLUE}E-Commerce Hub - Development Deployment${NC}"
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

# Change to docker directory
cd "$DOCKER_DIR"

print_status "Checking environment..."

# Create necessary directories
print_status "Creating necessary directories..."
mkdir -p data/{postgres,rabbitmq,redis,prometheus,grafana,loki,jaeger,alertmanager,nginx/logs}
mkdir -p backups

# Set proper permissions
print_status "Setting permissions..."
sudo chown -R 472:472 data/grafana 2>/dev/null || true
sudo chown -R 10001:10001 data/loki 2>/dev/null || true

# Pull latest images
print_status "Pulling latest Docker images..."
docker-compose pull

# Build custom images
print_status "Building custom microservice images..."
docker-compose build --no-cache

# Stop existing containers
print_status "Stopping existing containers..."
docker-compose down -v 2>/dev/null || true

# Start infrastructure services first
print_status "Starting infrastructure services..."
docker-compose up -d postgres redis rabbitmq

# Wait for infrastructure services to be healthy
print_status "Waiting for infrastructure services to be ready..."
sleep 30

# Check if infrastructure services are healthy
if ! docker-compose ps | grep -E "(postgres|redis|rabbitmq)" | grep -q "healthy"; then
    print_warning "Some infrastructure services may not be fully ready. Continuing anyway..."
fi

# Start monitoring services
print_status "Starting monitoring services..."
docker-compose up -d prometheus grafana loki promtail jaeger alertmanager node-exporter cadvisor

# Wait for monitoring services
print_status "Waiting for monitoring services to start..."
sleep 15

# Start microservices
print_status "Starting microservices..."
docker-compose up -d api-gateway order-service stock-service notification-service payment-service

# Wait for microservices to be ready
print_status "Waiting for microservices to be ready..."
sleep 30

# Start nginx load balancer
print_status "Starting Nginx load balancer..."
docker-compose up -d nginx

# Start development tools
print_status "Starting development tools..."
docker-compose up -d pgadmin redis-commander mailhog

# Display status
print_status "Checking service status..."
docker-compose ps

echo -e "\n${GREEN}================================================${NC}"
echo -e "${GREEN}Development Environment Deployed Successfully!${NC}"
echo -e "${GREEN}================================================${NC}"

echo -e "\n${BLUE}Available Services:${NC}"
echo -e "${YELLOW}Application:${NC}"
echo "  - Main Application: http://localhost"
echo "  - API Gateway: http://localhost:8080"
echo "  - Order Service: http://localhost:8081"
echo "  - Stock Service: http://localhost:8082"
echo "  - Notification Service: http://localhost:8083"
echo "  - Payment Service: http://localhost:8084"

echo -e "\n${YELLOW}Monitoring & Observability:${NC}"
echo "  - Grafana: http://localhost:3000 (admin/admin)"
echo "  - Prometheus: http://localhost:9090"
echo "  - Jaeger: http://localhost:16686"
echo "  - AlertManager: http://localhost:9093"

echo -e "\n${YELLOW}Development Tools:${NC}"
echo "  - pgAdmin: http://localhost:5050 (admin@ecommerce.dev/admin123)"
echo "  - Redis Commander: http://localhost:8081 (admin/admin123)"
echo "  - RabbitMQ Management: http://localhost:15672 (ecommerce_dev/dev_password)"
echo "  - MailHog: http://localhost:8025"

echo -e "\n${BLUE}To view logs:${NC}"
echo "  docker-compose logs -f [service-name]"

echo -e "\n${BLUE}To stop all services:${NC}"
echo "  docker-compose down"

echo -e "\n${BLUE}To stop and remove volumes:${NC}"
echo "  docker-compose down -v"

print_status "Development deployment completed!"