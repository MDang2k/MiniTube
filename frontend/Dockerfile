# Build from frontend/:  docker build frontend
# Stage 1: build the static files with Node.
FROM node:24-alpine AS build
WORKDIR /app

# Install dependencies first, from the lock file only, so this layer is cached until a dependency changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# Stage 2: serve them with nginx. The unprivileged image runs as a non-root user and listens on 8080.
FROM nginxinc/nginx-unprivileged:alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 8080
