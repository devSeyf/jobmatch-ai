# ---- Stage 1: build the React app with Node ----
FROM node:24-alpine AS build
WORKDIR /src

# Install packages first, so this layer is cached until package files change.
# "npm ci" installs exactly what package-lock.json says.
COPY package.json package-lock.json ./
RUN npm ci

COPY . ./
RUN npm run build

# ---- Stage 2: serve the built files with nginx (no Node needed) ----
# The "unprivileged" image runs as a non-root user and listens on 8080.
FROM nginxinc/nginx-unprivileged:alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist /usr/share/nginx/html
EXPOSE 8080
