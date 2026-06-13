const target =
  process.env['services__api__https__0'] ||
  process.env['services__api__http__0'] ||
  'http://localhost:5071';

module.exports = {
  '/api': {
    target,
    secure: false,
    changeOrigin: true,
    logLevel: 'info'
  }
};
