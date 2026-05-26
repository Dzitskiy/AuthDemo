FROM node:20.18-alpine AS build
WORKDIR /app

ARG VITE_API_BASE_URL=http://localhost:5007
ENV VITE_API_BASE_URL=$VITE_API_BASE_URL

COPY package*.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:1.27-alpine AS runtime
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
