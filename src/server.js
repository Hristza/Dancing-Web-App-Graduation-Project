const config = require('./config');
const { createApp } = require('./app');

const app = createApp();

app.listen(config.port, () => {
  console.log(`DanceHub работи на http://localhost:${config.port}`);
});
