-- Create separate databases for each microservice
CREATE DATABASE order_service;
CREATE DATABASE stock_service;
CREATE DATABASE notification_service;
CREATE DATABASE payment_service;

-- Grant permissions
GRANT ALL PRIVILEGES ON DATABASE order_service TO ecommerce_user;
GRANT ALL PRIVILEGES ON DATABASE stock_service TO ecommerce_user;
GRANT ALL PRIVILEGES ON DATABASE notification_service TO ecommerce_user;
GRANT ALL PRIVILEGES ON DATABASE payment_service TO ecommerce_user;