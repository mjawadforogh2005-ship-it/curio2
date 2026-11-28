if (typeof Chart !== 'undefined') {
  Chart.defaults.color = '#9db3d1';
  Chart.defaults.borderColor = 'rgba(120,170,255,.14)';
}
for (const canvas of document.querySelectorAll('canvas[data-points]')) {
  const fill = canvas.getContext('2d').createLinearGradient(0, 0, 0, 230);
  fill.addColorStop(0, 'rgba(53,212,255,.35)');
  fill.addColorStop(1, 'rgba(53,212,255,0)');
  new Chart(canvas, {type:'line',data:{labels:canvas.dataset.labels.split(','),datasets:[{
    label:'Estimated understanding',data:canvas.dataset.points.split(',').map(Number),
    borderColor:'#35d4ff',backgroundColor:fill,fill:true,tension:0.3,borderWidth:2.5,
    pointBackgroundColor:'#7ef0c4',pointBorderColor:'#06122a',pointRadius:4,pointHoverRadius:6
  }]}, options:{maintainAspectRatio:false,scales:{
    y:{min:0,max:100,grid:{color:'rgba(120,170,255,.12)'}},x:{grid:{color:'rgba(120,170,255,.08)'}}
  },plugins:{legend:{labels:{color:'#b9cdea'}}}}});
}
document.addEventListener('submit', event => {
  const button=event.submitter;
  if(button){button.disabled=true;button.setAttribute('aria-busy','true');button.textContent='Working…';}
});
window.addEventListener('pageshow', event => {if(event.persisted) location.reload();});
